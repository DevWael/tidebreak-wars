# Drills for every way of moving

What was wanted: [next/drills.md](next/drills.md). Short scenes without pictures, each with one question, on a ground made for them. All 415 together take about 10 to 20 seconds, and they are tests (`DrillTests`).

**Silly** is what a player would frown at, in points: about one for each second. Whoever drowns or never comes counts for a hundred. How it is added up: `DrillResult.Silly` in `src/SpeedTest/Drills.cs`.

## Before and now

All drills together: **7220 points before, 3522 now**. Nobody drowned before or now. One unit never came before, and none now.

In the game itself, sixty tanks over the bridge of the Mount, thirty from each side:

![Before a knot, now two columns](long-run/drills.jpg)

The same from above, as the drills see it:

![Thirty tanks over a bridge in each direction](../design/shots/drills-bridge.jpg)

![Four large ships out of the harbour and four into it](../design/shots/drills-harbour.jpg)

![Twelve tanks through a gap of two cells](../design/shots/drills-gap.jpg)

| Drill, all units on average | Silly before | Now | Back and forth before | Now | Took before, s | Now |
| --- | --- | --- | --- | --- | --- | --- |
| `bridge` | 102.3 | **40.7** | 11.7 | 1.9 | 52 | 40 |
| `gap-both` | 63.3 | **19.7** | 5.4 | 1.3 | 45 | 30 |
| `gap` | 49.1 | **22.8** | 5.7 | 0.7 | 42 | 35 |
| `gate` | 41.5 | **23.6** | 4.7 | 1.4 | 40 | 37 |
| `bridge-one` | 40.1 | **26.4** | 4.8 | 1.2 | 41 | 38 |
| `ashore` | 32.4 | **13.2** | 4.4 | 1.0 | 78 | 73 |
| `harbour` | 32.1 | **6.0** | 2.8 | 0.8 | 32 | 20 |
| `ferry` | 31.0 | **28.6** | 1.8 | 1.6 | 51 | 50 |
| `through` | 20.5 | **5.2** | 2.3 | 0.4 | 34 | 26 |
| `built-on` | 14.2 | **9.5** | 0.5 | 0.2 | 21 | 18 |
| `tide-go` | 11.1 | **3.9** | 1.0 | 0.4 | 0 | 0 |
| `crowd` | 8.5 | **2.2** | 0.9 | 0.2 | 29 | 24 |
| `behind` | 7.6 | **8.3** | 1.4 | 1.1 | 0 | 0 |
| `flyer` | 7.1 | **4.5** | 0.5 | 0.3 | 0 | 0 |
| `built` | 6.9 | **5.4** | 0.6 | 0.5 | 39 | 37 |
| `changes` | 6.7 | **4.6** | 0.0 | 0.0 | 19 | 17 |
| `diver` | 4.2 | **5.2** | 0.9 | 1.1 | 0 | 0 |
| `hurry` | 3.7 | **1.8** | 0.3 | 0.2 | 27 | 25 |
| `wall` | 3.6 | **1.7** | 0.8 | 0.4 | 0 | 0 |
| `slope` | 3.3 | **4.1** | 0.2 | 0.4 | 57 | 57 |
| `beyond` | 3.0 | **2.6** | 0.6 | 0.4 | 0 | 0 |
| `over` | 1.5 | **0.4** | 0.2 | 0.1 | 34 | 32 |
| `tide` | 0.6 | **0.5** | 0.1 | 0.1 | 0 | 0 |
| `edge` | 0.3 | **0.4** | 0.1 | 0.1 | 0 | 0 |
| `start` | 0.0 | **0.0** | 0.0 | 0.0 | 18 | 18 |
| `sortie` | 0.0 | **0.0** | 0.0 | 0.0 | 0 | 0 |

The worst twenty of before:

| Drill | Unit | How many | Silly before | Now | Back and forth before | Now | Took before, s | Now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| bridge | turtle | 60 | 472.4 | **198.1** | 61.53 | 7.33 | 179 | 137 |
| bridge | halberd | 60 | 407.9 | **158.6** | 48.50 | 6.52 | 139 | 102 |
| gap | turtle | 60 | 383.2 | **128.4** | 50.32 | 1.37 | 201 | 126 |
| gap | halberd | 60 | 303.8 | **128.5** | 38.57 | 2.22 | 128 | 102 |
| bridge | gun-truck | 60 | 219.3 | **74.5** | 25.83 | 3.82 | 68 | 46 |
| gate | turtle | 60 | 192.6 | **95.3** | 26.67 | 5.40 | 103 | 100 |
| ashore | turtle | 60 | 174.5 | **66.8** | 25.37 | 3.33 | 174 | 159 |
| bridge-one | turtle | 60 | 172.5 | **135.3** | 24.92 | 5.07 | 97 | 120 |
| through | turtle | 60 | 168.7 | **21.0** | 23.48 | 1.92 | 113 | 54 |
| bridge-one | halberd | 60 | 161.1 | **104.4** | 19.98 | 4.77 | 86 | 80 |
| gap-both | turtle | 12 | 153.0 | **47.9** | 12.00 | 1.83 | 89 | 52 |
| gap | gun-truck | 60 | 152.3 | **94.0** | 17.25 | 1.40 | 66 | 67 |
| harbour | groundswell | 8 | 148.9 | **21.2** | 14.12 | 2.00 | 95 | 41 |
| tide-go | groundswell | 12 | 144.1 | **51.7** | 9.58 | 2.50 | 0 | 0 |
| gate | halberd | 60 | 142.4 | **82.7** | 18.02 | 4.10 | 74 | 76 |
| gap-both | halberd | 12 | 123.2 | **41.7** | 9.58 | 2.33 | 71 | 40 |
| gap | skiff-lancer | 60 | 100.4 | **50.6** | 11.00 | 0.95 | 39 | 37 |
| gap-both | lamplighter | 12 | 97.6 | **22.6** | 8.58 | 1.67 | 55 | 27 |
| gap-both | groundswell | 12 | 94.8 | **27.4** | 8.00 | 1.75 | 71 | 41 |
| ferry | turtle | 12 | 94.0 | **79.1** | 5.92 | 2.58 | 108 | 110 |

Worse than before: diver splinter 6 (10.4, now 20.6), built turtle 12 (10.9, now 18.6), behind skiff-lancer 12 (37.0, now 44.0), slope skiff-lancer 12 (2.2, now 7.0), slope halberd 12 (6.3, now 10.2), behind shrike 12 (19.7, now 23.3), gap-both riflemen 12 (3.2, now 6.8), slope gun-truck 12 (4.1, now 7.4).

## What was wrong, and what became of it

All of it is in `src/Rules/World.Queues.cs` and `Push` in `World.Movement.cs`, and one habit of the crews, `Wit.Queues`. Without it they move as before, so both can be compared at any time.

| What one saw | Why | Now |
| --- | --- | --- |
| A knot in front of every bridge, gap and gate | Two who touched pushed each other with the same force, and nobody ever went first | One goes first: the nearest to the narrow place, and before him who comes out of it. The other slows down and stands before he touches him |
| Two columns meet on a bridge and mix | Both had the same way in the middle | When friends come the other way every vehicle keeps to the right half, and who comes from the wrong side joins the column 24 m before. When nobody comes, they use the whole width two abreast |
| Sixty tanks take two minutes through a gap, and the way behind it is full | The first ones through took the nearest places and stood there, and all others had to push past them | Who is in front gets a place at the far end, so the block fills from behind (`FarthestFirst`): 126 s, now 102 s |
| Trucks sent over the flats stay on the shore for ever | The sea closed the way while they were on it, no way was found, and with it the order was gone | They save themselves, wait, and go on with the order, as ships did before |
| Trucks drown in the middle of the flats | The water was there already, and they crawled on towards a goal 300 m away | Whoever is caught, or waits in line where the sea comes soon, goes to dry ground first, unless that is near on his way anyway |
| Twelve fighters look like one | All fly at the same point, and aircraft have no body for each other | Jets of one side slip aside from each other, never slower for it: 8.5 s one in the other, now 1.4 s |
| Ships and tanks side by side tremble | A hull is made of two to four circles, and each of them pushed: together more than it takes | They share the push |
| Who shoots is shoved away by those behind him | Whoever stands made room for whoever drives | Who stands and shoots stays |
| Ships jam in the shallows and lie on the mud until the next tide | They went on with their order until the water was gone | They go to deep water first and on from there |

**Tried and left out:** the one in front goes first, whoever that is (in a circle everybody waits for the next: up to 73 never came); soldiers in the queue as well (twice as slow through a gap); soldiers who keep to the right on a bridge (on the Nile Delta they went back and forth, and without it they are quicker); waiting before a gap until those who come out are through (20.4 instead of 22.5 points in that drill, too little for its code). **Not tried:** a way around when the gap is full. The sixty stand there for some 80 seconds, a way around on a real map is mostly longer than that, and each of them would have to search again, on a large map over the whole of it. The gap itself lets one tank through every 2.1 s, and a perfect column would do it in 1.85 s, so there is little left to win at the gap.

## Long ways over real maps

Three groups of twenty at once, two of them the same way and one against them, each at most 1.3 km in a straight line or two thirds of the map, with the sea coming and going (`drills maps=...`). Six beginnings for each map and unit; where a map has no room for a block of that size there are fewer.

| Map | Unit | Marches | Silly before | Now | Back and forth before | Now | Free way, s | Took before, s | Now | Lost or never there before | Now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Storm Coast | halberd | 6 | 113 | **71** | 16.2 | 6.4 | 304 | 396 | 383 | 2 | 0 |
| Storm Coast | gun-truck | 6 | 102 | **60** | 10.4 | 3.2 | 181 | 283 | 267 | 9 | 2 |
| Storm Coast | skiff-lancer | 6 | 27 | **14** | 4.6 | 2.5 | 94 | 106 | 102 | 0 | 0 |
| Storm Coast | riflemen | 6 | 20 | **20** | 0.8 | 0.8 | 364 | 422 | 423 | 0 | 0 |
| Nile Delta | halberd | 2 | 252 | **85** | 44.7 | 8.1 | 84 | 186 | 152 | 1 | 0 |
| Nile Delta | gun-truck | 4 | 176 | **84** | 29.3 | 7.9 | 54 | 115 | 100 | 0 | 0 |
| Nile Delta | skiff-lancer | 6 | 12 | **5** | 2.2 | 0.7 | 30 | 36 | 34 | 0 | 0 |
| Nile Delta | riflemen | 6 | 16 | **15** | 0.6 | 0.6 | 114 | 154 | 153 | 0 | 0 |
| Strait of Malacca | halberd | 4 | 42 | **33** | 4.9 | 2.6 | 96 | 135 | 133 | 1 | 0 |
| Strait of Malacca | gun-truck | 5 | 97 | **59** | 11.1 | 2.2 | 77 | 129 | 124 | 4 | 1 |
| Strait of Malacca | skiff-lancer | 6 | 34 | **14** | 5.8 | 2.1 | 28 | 38 | 34 | 0 | 0 |
| Strait of Malacca | riflemen | 6 | 13 | **13** | 0.5 | 0.5 | 114 | 142 | 141 | 0 | 0 |

Together 3891 points before and 2206 now. Of 3780 units 17 drowned or never came before, and 3 now.

Whoever waits on the shore for the ebb does not count as standing. That is why tanks on Storm Coast take so much longer than their free way: they start again together when the way opens, and then they all are there at once.

Fields and hedges of the branch `rich-land` stop nobody, so nothing here changes with them. It has not been run together with them.

## Does it change matches?

Yes: every match in which vehicles or ships move is another one than before.

Two equal computers on Hard, each seed from both sides, one side with the rule and the other without:

| Coast | Seeds | With : without | Open after an hour |
| --- | --- | --- | --- |
| Storm Coast | from 5000, before the last two repairs | 18 : 16 | 6 |
| Nile Delta | from 5000, before the last two repairs | 21 : 19 | 0 |
| Storm Coast | from 7000, after the first round | 18 : 17 | 5 |
| Nile Delta | from 7000, after the first round | 20 : 20 | 0 |
| Nile Delta | from 9000, with everything of today | 20 : 20 | 0 |
| Storm Coast | from 9000, with everything of today | 23 : 12 | 5 |
| Storm Coast | from 11000, with everything of today | 18 : 17 | 5 |

As it is today 61 : 49, and with all before it 138 : 121. So whoever has the rule may win a little more often, which chance alone could do as well (about one time in three). In the game both sides have it. 280 matches would not show a small difference.

**Time of a tick:** 1.1 % more, ± 0.9 %. Rich matches of six Admirals with 700 to 1300 units, minutes 3 to 5, six seeds. Two of the same match run in turns, tick by tick, and one of them forgets the habit (`ticks pair=Queues`). The same with nothing forgotten gives −0.3 % ± 0.5, so the count is fair. In the first round it was compared between two programs, one after the other, and "no cost" was found: that was noise. Counted like this it was near 4 % at first, and half of that was that every vehicle read the next 40 stops of its way again every two seconds.

## Missions

The rule holds in missions too. No mission had to be changed for it: none became too short or too easy. `nine4two`, which was won in 8 minutes with the first version of the rule, takes 9.5 minutes on Easy as before (30 plays), and its test asks for 9 at least. The first five missions were counted with twelve plays, the others with six on Easy and Hard, with the pilot of the tests. `nine3` on Hard looks a little harder: 9 of 12 and 22 of 30 won, without the rule 12 of 12 and 26 of 30. Of the missions for two only those of the first campaign were counted; the others passed their tests. `ten2` on Easy took 24 minutes instead of 20; why was not looked into.

| Mission | Level | Plays | Won without | Won with | Minutes without | With |
| --- | --- | --- | --- | --- | --- | --- |
| nine1 | Easy | 12 | 12 | 12 | 5.8 | 5.8 |
| nine1 | Medium | 12 | 11 | 12 | 6.0 | 6.3 |
| nine1 | Hard | 12 | 12 | 11 | 7.5 | 7.1 |
| nine1 | Admiral | 12 | 10 | 8 | 6.5 | 6.2 |
| nine2 | Easy | 12 | 12 | 12 | 19.9 | 21.1 |
| nine2 | Medium | 12 | 12 | 12 | 18.5 | 18.5 |
| nine2 | Hard | 12 | 12 | 12 | 18.3 | 18.7 |
| nine2 | Admiral | 12 | 12 | 12 | 19.1 | 18.7 |
| nine3 | Easy | 12 | 12 | 12 | 12.9 | 12.7 |
| nine3 | Medium | 12 | 12 | 12 | 14.1 | 13.7 |
| nine3 | Hard | 12 | 12 | 9 | 16.0 | 13.9 |
| nine3 | Admiral | 12 | 8 | 9 | 14.3 | 14.9 |
| nine4 | Easy | 12 | 12 | 12 | 9.4 | 9.7 |
| nine4 | Medium | 12 | 11 | 12 | 13.6 | 13.5 |
| nine4 | Hard | 12 | 12 | 12 | 19.9 | 16.2 |
| nine4 | Admiral | 12 | 10 | 12 | 13.4 | 13.4 |
| nine5 | Easy | 12 | 12 | 12 | 25.7 | 25.2 |
| nine5 | Medium | 12 | 12 | 12 | 25.2 | 23.5 |
| nine5 | Hard | 12 | 12 | 12 | 30.0 | 29.3 |
| nine4two | Easy | 30 | 30 | 30 | 9.5 | 9.5 |
| nine4two | Medium | 30 | 30 | 30 | 12.6 | 13.6 |
| nine3 | Hard | 30 | 26 | 22 | 15.9 | 14.3 |
| ten1 | Easy | 6 | 6 | 6 | 7.9 | 7.8 |
| ten1 | Hard | 6 | 6 | 6 | 8.1 | 8.0 |
| ten2 | Easy | 6 | 6 | 6 | 20.0 | 24.3 |
| ten2 | Hard | 6 | 6 | 6 | 18.8 | 19.6 |
| ten3 | Easy | 6 | 6 | 6 | 12.9 | 13.0 |
| ten3 | Hard | 6 | 6 | 6 | 13.3 | 13.3 |
| ten4 | Easy | 6 | 6 | 6 | 16.1 | 15.9 |
| ten4 | Hard | 6 | 3 | 5 | 15.2 | 17.9 |
| ten5 | Easy | 6 | 6 | 6 | 9.8 | 9.8 |
| ten5 | Hard | 6 | 5 | 6 | 9.7 | 9.8 |
| xi1 | Easy | 6 | 6 | 6 | 11.5 | 11.5 |
| xi1 | Hard | 6 | 6 | 6 | 13.0 | 13.4 |
| xi2 | Easy | 6 | 6 | 6 | 16.5 | 16.5 |
| xi2 | Hard | 6 | 6 | 6 | 16.5 | 16.5 |
| xi3 | Easy | 6 | 6 | 6 | 13.6 | 13.5 |
| xi3 | Hard | 6 | 6 | 6 | 14.2 | 14.2 |
| xi4 | Easy | 6 | 6 | 6 | 12.4 | 12.7 |
| xi4 | Hard | 6 | 6 | 6 | 14.4 | 14.7 |
| xi5 | Easy | 6 | 6 | 6 | 15.1 | 16.1 |
| xi5 | Hard | 6 | 6 | 6 | 15.3 | 14.7 |
| xii1 | Easy | 6 | 6 | 5 | 10.6 | 11.1 |
| xii1 | Hard | 6 | 6 | 6 | 12.4 | 12.0 |
| xii2 | Easy | 6 | 6 | 6 | 12.4 | 12.4 |
| xii2 | Hard | 6 | 6 | 6 | 13.5 | 14.6 |
| xii3 | Easy | 6 | 6 | 6 | 22.8 | 23.3 |
| xii3 | Hard | 6 | 6 | 6 | 26.1 | 24.2 |
| xii4 | Easy | 6 | 6 | 6 | 21.9 | 21.9 |
| xii4 | Hard | 6 | 5 | 6 | 22.7 | 21.6 |
| xii5 | Easy | 6 | 6 | 6 | 10.4 | 10.6 |
| xii5 | Hard | 6 | 5 | 5 | 10.9 | 10.8 |
| nine1two | Easy | 6 | 6 | 6 | 12.8 | 12.8 |
| nine1two | Hard | 6 | 2 | 3 | 9.9 | 11.3 |
| nine3two | Easy | 6 | 6 | 6 | 12.3 | 12.6 |
| nine3two | Hard | 6 | 5 | 6 | 13.4 | 14.8 |
| nine5two | Easy | 6 | 6 | 6 | 16.6 | 16.1 |
| nine5two | Hard | 6 | 5 | 6 | 28.2 | 25.1 |

## Not reached, not proven

- Sixty tanks still need about twice as long through a gap as they would in one perfect column: who comes from the side has to turn first.
- Two groups that meet in a gap for one, and large ships in a harbour, still slide through each other for a moment.
- Twelve large ships that are sent along the flats while the water falls: some of them still lie dry.
- Giants touch no friend and nobody touches them: a giant walks through its own army. That is as it was made, and nothing was changed. Two giants of friends can stand one in the other.
- A hovercraft or a soldier counts a step in the bottom of the sea as a cliff, also deep under water, and drives around it. On the real maps that cuts off nothing (at most 1.2 % of the sea, Strait of Malacca), so it was left.
- Three of 3780 units still drown on long ways: the sea was quicker than the way back.
- Five of the repairs were looked at in the game itself, on the Bay of the Mount (`tools/stage.sh` with `--march` and `--without=Queues`): the bridge from both sides, the bridge one way, two groups through each other, twelve large ships that meet, and twelve jets. All five are better. But the ships still huddle for some 15 seconds while they pass each other, before they come apart; after 65 seconds all lie in their places, and before they were still in the knot. The gap, the landing craft and the trucks on the flats were only seen from above or as numbers, and nothing was seen on a Mac.
- The silly points are our own measure. Nobody asked players for the weights.

## What units do: orders and abilities

Orders and abilities, each in a short scene of its own: `src/SpeedTest/OrderDrill.cs` (26 orders, and 50 pairs of one order while another one runs) and `src/SpeedTest/AbilityDrill.cs` (every special ability of every unit against its card). One unit of 13 kinds, and a mixed army of 40: 12 Halberds, 10 Riflemen, 6 Missile Teams, 6 Skiff-Lancers, 3 Gun Trucks, 3 Lightkeepers.

| | Before | Now |
| --- | --- | --- |
| Silly points in 719 scenes with orders | 788 | **33** |
| Units that did not do what they were told | 34 | **5**, all in the army of 40, never more than 3 in one scene |
| Promises of abilities not kept, of 401 | 12 | **0** |
| Afterburner and Low Pass used by crews in 20 matches on Hard | 0 times | 112 times |

Before is the same drill with `Wit.Obeys` taken away (`duties without=Obeys`, `abilities without=Obeys`). All repairs hang on that one habit.

### What was wrong, worst first, and what became of it

| | What a player saw | Why | Now |
| --- | --- | --- | --- |
| 1 | Hovercraft told to retreat stayed where they were, under fire, always | The way home was only for land, foot and ships. A hovercraft looked for "safe from the sea", and it always is | They go home |
| 2 | Engineers beside a hurt vehicle did not finish it. They walked halfway, turned round, and began again; to wide vehicles and hovercraft they did not go at all | They chose a place under its hull, ended up beside that, too far away to work, and went home | They look for a free place beside the hull (`MendPlace`), also in the room that is kept free for the vehicle itself |
| 3 | One squad on an attack-move walked past a weak enemy and left him alive, shot in the back | The way to the goal was worth more to it than a cheap enemy, so it took one step after another and never stood to shoot | With a target in reach it goes away from him only to a better place. It still closes in as before |
| 4 | No jet used Afterburner or Low Pass by itself: 83 jets in 20 matches, 0 times | The crews of jets only knew abilities that load faster | Afterburner after another aircraft that is far, or out of the fire when badly hurt; Low Pass just before the bombs fall (`ConsiderHurry`) |
| 5 | A mixed group in a line stood in heaps: 6 of 40 more than 9 m off the line | Each kind of unit took the whole line for itself | All share one line, in the order in which they stand already |
| 6 | In an attack of 40, one to four Riflemen stood behind the others and never shot, in 12 of 21 scenes | All chose the same nearest place in reach | Each takes a free place of its own (`OwnFiringPlace`). And who fires at a place goes two metres further in than his range before he stops: right at the edge the next friend pushed him out again before he could fire, for ever. In 2 of 21 scenes the last rifleman is still on his way after 45 seconds, and gets there later |
| 7 | Field Workshop with nobody hurt, and Curtain Up with nobody to copy, did nothing and were used up for 40 and 45 seconds | Nobody asked | They stay ready, and the button only makes the sound for "not possible now" |
| 8 | Computers on Hard hardly dug in: 238 squads, 6 times | What it is worth was measured for a tank that locks down for reach | A squad that guards digs in when somebody shoots at it, if its crew may (Hard and Admiral; people have to allow it) |
| 9 | Cover Tracks: "Nobody finds the hacker", and everybody near saw him | The card was wrong. The rule is meant so: the link of a hacked building does not show him, but guards close by can see and stop him | The card says what it does: "Only those close by find the hacker for 10 seconds", in all languages |

**Repaired with it, from the drills for moving:** the softer push between friends in a narrow place also worked between enemies. Two tanks that met head on slipped past each other and drove off half dead instead of fighting it out. An enemy blocks the way again.

**Matches:** 40 on Hard on each of two coasts, with these habits against without them: Storm Coast 17 to 14 (9 open after an hour), Nile Delta 20 to 20. That was before the repair of the push between enemies, which both sides had alike.

**Cost of a tick** in the richest match, with and without these habits, 12 pairs: +0.27 % ± 0.08. The same measured with nothing taken away: +0.32 % ± 0.24. So nothing that can be measured.

**Missions.** Two of them were looked at again, 30 plays for each number, without and with the rule of the narrow places:

| Mission | Level | Won without | With, before | With, now |
| --- | --- | --- | --- | --- |
| xii1 | Easy | 28 | 26 | 28 |
| xii1 | Hard | 30 | 26 | 30 |
| nine3 | Hard, 120 plays | 95 | not counted | 94 |

In xii1 the first fight went wrong. The places of a group were dealt out so that who is in front goes to the far end. For a move that is right. On an attack the first ones drove past the goal, met the enemy alone, and the chairs stood a minute too late, so that Grandma did not get home before the sea. Now an attack deals out its places as before. nine3 seemed to lose four of 30; over 120 plays there is no difference. Sharp battles are laid out to the second and keep the old way of driving (`Match.cs`).

**Two rows of the first table were no faults.** Three engineers sent to one building: in a match only the first one is used up, because the building changes hands at once; the drill had left that out. And Star Shell of the Groundswell works, but computers send that ship where there is nothing to light up: in 20 matches it had no known enemy building within 160 m for 76 % of the time. That is a question for the computer, not for the ability.

What is meant, and stays: who was told to dig in or to lock down does not leave for an attack order, he waits until the enemy comes to him. Star Shell and Lead Drone without a known building light up what lies ahead: that is a use. The crate of the Stork does nothing more while the Stork itself is there, because it cheers its friends in the same way; it helps when the Stork has gone.

What is right already: guard, being lured away, all four stances, being shot at from out of reach, patrol, four points with Alt, a target between two points, reverse, scatter, stop, a changed mind, a target that is gone, and every pair of orders. No shot at what cannot be hurt, nobody at the other end of the map. Every ability begins, lasts and is ready again to a fifth of a second as its row in `abilities.csv` says, and the numbers that the drill can read on the cards are the numbers in the rules.

Not drilled again, because tests ask for all of it already: houses (`HouseTests`), loading, unloading and drops from the air (`TransportTests`), rally points (`EconomyTests`), and the big weapons with their warning, their harm, their countdown and the computers that use them (`PowerTests`, `NationalWeaponTests`, `PowerMindTests`).

## How units stand

Four things from a played match: thirty ships in a bay looked like one heap, new tanks filled the yard in front of a factory, no lane stayed free, and vehicles on a shoal stood on each other when the sea came. `parks` measures it, with 12 and with 30 units.

Points for a hundred units: 100 for each hull inside another one and for each unit lost, 40 for less than a metre of air, in a fleet a little for bows that look everywhere, in a yard a little for mixed kinds and for everybody who cannot drive off.

![Before and now: a bay, a dock and the yard of a factory](../design/shots/drills-standing.jpg)

*Drawn from the drills. One colour is one kind, the point is the bow.*

| Drill | Units | Points before | Now | What was wrong | How it is now |
|---|---|---|---|---|---|
| Shoal when the sea comes | 45 | 207 | 131 | 30 drowned | 7 drown. The dry top is full |
| Shoal when the sea comes | 30 | 214 | 100 | 21 drowned | All live, hull against hull |
| Shoal when the sea comes | 20 | 207 | 40 | 13 drowned | All live, no hull inside another one |
| Shoal when the sea comes | 12 | 150 | 0 | 6 drowned | All live, 1.7 m of air |
| New ships from a dock, as in [a played match](whole-evening.md) | 60 | 66.4 | 6.9 | All 60 hull to hull, 9 inside another one | 5 still too close, the bows the same way |
| Fleet with an attack-move | 30 | 43.1 | 5.9 | 25 too close | They arrive as before. When it is quiet, whoever lies too close takes a berth |
| New ships from a dock | 30 | 48.4 | 0 | 28 with less than 1 m of water between them | 4 m, all bows the same way |
| Fleet into a bay | 30 | 47.6 | 0 | 4 inside another hull, 20 too close | Half lie in the bay in rows, half outside, and the mouth is free |
| Fleet on the open sea | 30 | 45.2 | 0 | 26 too close | Rows, 4 m |
| Ships one after the other | 30 | 40.4 | 0 | 21 too close | Rows, 4 m |
| Yard of a factory | 30 | 33.0 | 0 | Kinds mixed, 30 % could not drive off | Rows by kind that look outward, everybody gets out |
| Gathering point | 30 | 29.0 | 0 | The same | The same |
| Mixed vehicles to one place, by an order | 30 | 0 | 0 | Nothing | Unchanged: an order means what it says |

A unit that is lost counts for 300 points here, and a hull inside another one for 100. The first table that was sent around counted 100 for both.

**What it does now** (`Wit.Parks` for vehicles and `Wit.Berths` for ships, `parks without=Parks,Berths` shows the old way):

- **Berths** (`World.Berths.cs`). A ship gets a rectangle by its own length and width, with 4 m of water before the bow and 2.5 m beside it. Its bow looks the way of those who lie there already, or the way it came. The rows belong to the map, so ships from different orders share them.
- **A full bay.** The next free berth is outside, on the side where the mouth is, and not behind the land. Nobody anchors in water narrower than 40 m, nor 24 m before and behind it, or the others would be locked in. Within 30 m of where it was sent a ship may lie in a narrow water, and it never goes more than 50 m further for the sake of the others: a river is narrow everywhere.
- **Only where a ship comes to rest.** On a patrol, at a waypoint and in an attack it goes to the exact place, as before: a fleet that spread out before the fight lost it.
- **In missions** only people have these habits. Whom the story moves goes right to where the story says. Where something has to be brought to a place, nobody has berths. In The Last One Home eight boats and the last one have to lie at one quay, and with berths nobody could win it any more. A mission can also say `"tight": true`: then vehicles stand where they are sent. Only The Stove for two does. Faultless pilots won it on Medium in 20 of 24 plays with these habits, and in 24 of 24 without. No single habit was the cause. The sharp battles do without it: they are laid out to the metre.
- **Whoever is pushed off his berth** drifts back without turning round. If somebody lies there, he takes the next free one.
- **Transports** that go near a shore get no berth: they are sent there to land or fetch somebody.
- **Rows in the yard** (`World.Yards.cs`). What comes out of a factory stands in rows of one kind, eight in a row, with a lane of 7 m straight out of the door. With a gathering point the rows begin there. Soldiers and aircraft do as before.
- **Out of the front.** On the maps with left and right exchanged (Nile Delta, Bay of the Mount) the new units of the second player left the factory through the back. They now leave by the front, as those of the first player do.
- **When the sea comes** a unit looks for a free level place, as before. If there is none, it takes any dry place with some room, on a slope too, and in the end a tighter one. Before, it found nothing, stood still and drowned a few metres from dry ground.

### Does it change matches, and what does it cost?

With against without, Hard on both sides:

| | With | Without | Open after an hour |
|---|---|---|---|
| Nile Delta | 22 | 18 | 0 |
| Storm Coast | 17 | 19 | 4 |

- **Matches:** no side is stronger. Earlier states of these rules played 200 more: 106 won with, 86 without, 8 open. That is also within luck, with a small lean to those who have them.
- **Movement drills:** 3,494 points, 3,498 before.
- **A tick** costs 1.2 % more on average (± 0.5), mostly from three of 24 measurements in which the computers did something else in one of the two copies. The others are at 0 to 1 %.
- **Missions:** all are won as often as before, within luck, on Easy, Hard and Admiral.
- **Not reached:** two fleets that pass each other in the mouth of a harbour take longer than before: four of the largest ships each way 51 s and not 41, middle ones 26 and not 23, small ones 14 and not 12. Nobody anchors in the mouth, so that is not the reason. Two cheap repairs were tried, and both made the drills worse as a whole (3,552 points and not 3,494): not to count the ships that still lie there when the order comes, and less water between the berths. Not tried: the smaller fleet waits until the other one is through. On a shoal with 45 vehicles 7 still drown. In a bay without a way out the ships that find no berth lie close together, as before.
- **How much the harbour depends on chance:** one of eight ships that lies elsewhere when the order comes makes 9 or 15 points of the same drill with the same rules. So its test plays five starts (`drills drill=harbour start=0` to `4`) and takes the mean: 12.4 points, and it may be 14 at most. Without berths it is 8.4, which is the price named above, and without queues 72.

### Seen in a match

Somebody played with the new places and saw what no drill had shown ([whole-evening.md](whole-evening.md)). Each is a scene now (`seen`, `seen without=Parks,Berths`):

| Scene | Before | Now | What it does now |
|---|---|---|---|
| 48 vehicles, a river bed and behind it a gap of two cells, the sea comes | One stands 25 s in danger, 3.3 s on average | 3 s at most, 0.3 s on average | Nobody drives down while so many are in front that the sea would come first. He waits on the bank |
| The same, how many are over before the sea comes | 40 | 23 | The price for it. The others keep their order and go with the next ebb |
| The same, and the player gives the order again after ten seconds: how many are over (`river-twice`) | 14 | 30 | Whoever says it twice means it (`Wit.Insists`): they go anyway, as far as the sea lets them. None is lost. Only for people, because computers repeat their orders all the time |
| Six idle vehicles in a river bed while the sea rises | 18 s in the water | 1.6 s | Whoever has nothing to do there leaves when his feet get wet, and not at the last moment |
| 24 sent into a fort, near a corner | 8 stand outside behind the wall | 0 | Near is what is near by the way, not through a wall |
| A yard of 30 after a small fight | 3 to 6 not back | 0 to 1 | His place in the row stays his while he fights, and he goes back when all is quiet |
| Idle before the door of the factory | 1 of 4 stays | 0 | He goes into the rows |
| A fleet with an attack order at a bar, the water is too low (`mouth`) | 9 of 9 lie in a heap | 0 | They turn the bow the way they will sail, and drift apart. This was the heap before the docks of the computers |
| A fleet from three sides comes to rest after an attack (`home`) | 9 of 9 lie in a heap | 0 | Whoever lies across another one takes a berth. The first keeps its bow, the others take the same |
| Four submarines sent to where they could not hide at ebb, with deep water within 30 m (`hides`) | 4 leave by themselves later | 0 | They go to the deep water at once. Where none is so near the order counts, and they leave when the sea falls |
| A Naval Yard makes ships and hovercraft in turns (`parks drill=pier`), 12 of them | 4 lie in each other | 0 | On the water a new hovercraft gets a berth among the ships. With a gathering point on land it stands in the rows there |
| Twelve new ships, no gathering point, the mouth of the bay is right beside the dock (`bay`) | All 12 in the half with the dock | 7 there, 4 in the other half, 1 in the mouth | They gather around the middle of the water near the dock, and not around its door |

**Not like a parade.** Seven Skiff Lancers in one row, with equal gaps and equal bows, looked drawn with a ruler. Now each place in a yard has its own few degrees (up to 4.6), and about every fourth one lies 2 m out of its row. It belongs to the place and not to chance, so both sides have the same. Ships stay straight: with it, 6 and not 3 of 60 lay in each other in a full bay.

**Aground.** A ship that fled from the falling water stopped at the very edge of the deep, and a push of a neighbour set it aground for the whole ebb. Now it lies down in water that stays (drill `tide`, twelve large ships: 24 points and now 2).

**An army of the computer as a tight ball** was seen once, beside a vent. In 12 matches 2 % of the idle vehicles stand closer than 1.5 m to another, and the air to the next one is 12 m on average (counted up to 20). The only ones that wait for the ebb hull at hull are pairs of gold runners. Letting them drive apart was tried: it changed nothing there, and in the river scenes one stood badly for 17 s and not 3. So nothing was changed.

`rest` counts how ships lie in whole matches of the computer against itself. 48 matches on Hard, 20 minutes each, before and now: ships closer than 1.5 m to another 5.8 and 2.4 % (Storm Coast), 5.8 and 3.0 % (Amber Estuary). Of those with a neighbour within 12 m, the bow points another way for 29 and 22 % on Storm Coast. On Amber Estuary it did not get better: 49 and 48 %, and 0.6 % and not 0.2 % lie in another hull. Aground are 2.6 and 2.6 % on Storm Coast, 3.4 and 2.6 % on Amber Estuary. What is left are mostly empty ferries that wait for the water.

**Ships in another hull on Amber Estuary** (0.2 and 0.6 %) were looked at one by one. 104 of the 183 looks came from 3 of 24 matches: a few pairs in narrow water, most of them on their way and waiting for the tide. In 48 other matches it was 0.4 % before and 0.4 % now, so the first number was mostly chance; there the bows got better too (34 and 28 %), and ships closer than 1.5 m fell from 6.0 to 3.1 %. Tried and left out: a ship that waits does not turn its bow while another hull touches it. With it 0.7 % lay in another, and 4.2 % were closer than 1.5 m.

## The drills

| Drill | How many | What happens |
| --- | --- | --- |
| `start` | 1 | Turns round, goes 70 m, then across, and stops right there |
| `crowd` | 1, 12, 60 | All to one point |
| `slope` | 1, 12 | Along the side of a hill |
| `over` | 1, 12 | Over the hill |
| `bridge` | 12, 60 | Over a bridge, half of them in each direction |
| `bridge-one` | 12, 60 | Over a bridge, and nobody comes the other way |
| `gate` | 12, 60 | Through a gate in a wall of their own |
| `gap` | 1, 12, 60 | Through a gap of two cells, for ships a strait |
| `gap-both` | 12 | The same, half of them in each direction |
| `through` | 12, 60 | Two groups through each other |
| `built` | 12 | Three buildings come up right in their way |
| `built-on` | 12 | Somebody builds where they stand, then they go to the other side of it |
| `harbour` | 2, 8 | Half of them out of the harbour and half into it |
| `tide` | 1, 12 | Stands on the flats while the water rises, or a ship while it falls |
| `ashore` | 1, 12, 60 | From the field into the sea, and on to another place on land. For hovercraft |
| `ferry` | 4, 12 | Into landing craft, along the shore, out again and up to the field |
| `sortie` | 1, 12 | From their airfields to one target and back. For jets |
| `tide-go` | 1, 12 | Is sent along the flats just before the water comes |
| `edge` | 1, 12 | An enemy who stands just within the range |
| `beyond` | 1, 12 | Is told to attack one who stands a little out of range |
| `wall` | 1, 12 | A wall between shooter and target |
| `behind` | 1, 12 | A target that goes behind a hill |
| `flyer` | 1, 12 | A target that flies past |
| `diver` | 1, 6 | A target that dives |
| `hurry` | 1, 12 | Twelve orders in four seconds, to places near each other |
| `changes` | 1, 12 | Is sent there and back again, six times, and then there |

Units: a tank, a very large one, a gun truck, a fast one on wheels, a hovercraft, a turtle that swims, soldiers, ships of three sizes, a drone, a jet and a giant. Of the largest there are never more than two, and of large ships twelve. The ground: a field, a hill, a river with a bridge of 16 m, a cliff with a gap of two cells, a shore that the sea covers, open sea with a strait, a harbour (`DrillGround.cs`).

```
dotnet run -c Release --project src/SpeedTest -- drills [drill=gap,bridge] [unit=halberd] [n=12] [top=20] [without=Queues]
dotnet run -c Release --project src/SpeedTest -- drills drill=bridge unit=halberd n=60 track=/tmp/a.txt
dotnet run -c Release --project src/SpeedTest -- drills maps="Storm Coast,Nile Delta" [unit=gun-truck] [n=20] [seeds=3] [from=1] [without=Queues]
dotnet run -c Release --project src/SpeedTest -- ticks pair=Queues minutes=5 seed=7
tools/drill_film.py /tmp/a.txt film.webp [with=/tmp/b.txt]
dotnet run -c Release --project src/SpeedTest -- whole 40 Hard new=-32769 old=-98305 from=7000 map="Storm Coast"
```

The very first table had 6211 points. After it two drills were made fairer: the deep water off the shore was too narrow for ships, and in `changes` the way to the places of the earlier orders counted as too far. All numbers here, also those of before, are with the drills as they are now.

## All of them now

| Drill | Unit | How many | Silly | Free way, s | Took, s | Too far | Turns on the spot | Back and forth | Stood, s | No shot, s | Wrong water, s | Drowned | Never came | First to last, s | One in the other, s |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| bridge | turtle | 60 | 198.1 | 22 | 137 | 122% | 1.15 | 7.33 | 11.2 | 0.0 | 0.0 | 0 | 0 | 101 | 0.0 |
| bridge | halberd | 60 | 158.6 | 18 | 102 | 115% | 0.67 | 6.52 | 7.4 | 0.0 | 0.0 | 0 | 0 | 55 | 0.0 |
| bridge-one | turtle | 60 | 135.3 | 27 | 120 | 51% | 1.26 | 5.07 | 9.2 | 0.0 | 0.0 | 0 | 0 | 75 | 0.0 |
| gap | halberd | 60 | 128.5 | 23 | 102 | 48% | 0.66 | 2.22 | 16.8 | 0.0 | 0.0 | 0 | 0 | 90 | 0.0 |
| gap | turtle | 60 | 128.4 | 28 | 126 | 34% | 1.59 | 1.37 | 13.0 | 0.0 | 0.0 | 0 | 0 | 89 | 0.0 |
| bridge-one | halberd | 60 | 104.4 | 21 | 80 | 49% | 0.49 | 4.77 | 7.2 | 0.0 | 0.0 | 0 | 0 | 94 | 0.0 |
| gate | turtle | 60 | 95.3 | 27 | 100 | 57% | 0.25 | 5.40 | 3.2 | 0.0 | 0.0 | 0 | 0 | 65 | 0.0 |
| gap | gun-truck | 60 | 94.0 | 16 | 67 | 37% | 0.71 | 1.40 | 11.3 | 0.0 | 0.0 | 0 | 0 | 58 | 0.0 |
| gate | halberd | 60 | 82.7 | 22 | 76 | 56% | 0.12 | 4.10 | 3.2 | 0.0 | 0.0 | 0 | 0 | 37 | 0.0 |
| ferry | turtle | 12 | 79.1 | 42 | 110 | 78% | 0.76 | 2.58 | 4.5 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| bridge | gun-truck | 60 | 74.5 | 12 | 46 | 63% | 0.54 | 3.82 | 2.9 | 0.0 | 0.0 | 0 | 0 | 37 | 0.0 |
| ashore | turtle | 60 | 66.8 | 63 | 159 | 24% | 0.72 | 3.33 | 5.1 | 0.0 | 0.0 | 0 | 0 | 45 | 0.0 |
| tide-go | groundswell | 12 | 51.7 | 0 | 0 | 0% | 0.16 | 2.50 | 0.0 | 0.0 | 13.1 | 0 | 0 | 158 | 0.0 |
| gap | skiff-lancer | 60 | 50.6 | 10 | 37 | 14% | 1.08 | 0.95 | 2.5 | 0.0 | 0.0 | 0 | 0 | 21 | 0.0 |
| gap | steppe-raider | 60 | 49.8 | 10 | 36 | 31% | 0.45 | 1.03 | 4.4 | 0.0 | 0.0 | 0 | 0 | 25 | 0.0 |
| gate | gun-truck | 60 | 48.7 | 15 | 43 | 39% | 0.12 | 2.73 | 1.6 | 0.0 | 0.0 | 0 | 0 | 25 | 0.0 |
| bridge | skiff-lancer | 60 | 48.2 | 8 | 27 | 45% | 0.56 | 2.83 | 1.0 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| gap-both | turtle | 12 | 47.9 | 21 | 52 | 33% | 0.28 | 1.83 | 2.6 | 0.0 | 0.0 | 0 | 0 | 31 | 0.0 |
| behind | skiff-lancer | 12 | 44.0 | 0 | 0 | 0% | 1.23 | 5.92 | 0.5 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap-both | halberd | 12 | 41.7 | 18 | 40 | 39% | 0.18 | 2.33 | 1.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| bridge-one | skiff-lancer | 60 | 40.8 | 10 | 30 | 24% | 0.39 | 2.32 | 1.6 | 0.0 | 0.0 | 0 | 0 | 17 | 0.0 |
| bridge-one | gun-truck | 60 | 37.9 | 14 | 37 | 21% | 0.14 | 1.40 | 3.3 | 0.0 | 0.0 | 0 | 0 | 23 | 0.0 |
| gap | riflemen | 60 | 35.8 | 31 | 62 | 14% | 0.22 | 2.87 | 0.8 | 0.0 | 0.0 | 0 | 0 | 22 | 0.0 |
| ferry | turtle | 4 | 35.6 | 41 | 68 | 66% | 0.07 | 1.75 | 0.9 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| ferry | halberd | 12 | 34.8 | 35 | 58 | 60% | 0.05 | 2.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| ferry | skiff-lancer | 12 | 33.1 | 23 | 35 | 59% | 0.28 | 2.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| ferry | gun-truck | 12 | 28.6 | 29 | 42 | 53% | 0.15 | 2.00 | 0.2 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| bridge | steppe-raider | 60 | 28.0 | 8 | 22 | 32% | 0.21 | 1.38 | 0.8 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| gap-both | groundswell | 12 | 27.4 | 23 | 41 | 38% | 0.00 | 1.75 | 0.2 | 0.0 | 0.0 | 0 | 0 | 25 | 0.0 |
| gate | steppe-raider | 60 | 24.9 | 9 | 23 | 32% | 0.05 | 1.43 | 0.5 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| gap | lamplighter | 12 | 24.0 | 20 | 34 | 31% | 0.00 | 1.58 | 0.4 | 0.0 | 0.0 | 0 | 0 | 18 | 0.0 |
| behind | halberd | 12 | 23.7 | 0 | 0 | 0% | 0.39 | 4.08 | 0.3 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | shrike | 12 | 23.3 | 0 | 0 | 0% | 0.24 | 4.92 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | halberd | 60 | 23.0 | 27 | 48 | 25% | 0.01 | 1.30 | 0.5 | 0.0 | 0.0 | 0 | 0 | 18 | 0.0 |
| wall | turtle | 12 | 22.9 | 0 | 0 | 0% | 0.02 | 5.42 | 0.3 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| gate | skiff-lancer | 60 | 22.9 | 9 | 21 | 21% | 0.07 | 2.23 | 0.3 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| gap-both | lamplighter | 12 | 22.6 | 15 | 27 | 36% | 0.00 | 1.67 | 0.1 | 0.0 | 0.0 | 0 | 0 | 16 | 0.0 |
| ferry | halberd | 4 | 22.4 | 36 | 48 | 59% | 0.00 | 1.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| ferry | steppe-raider | 12 | 22.0 | 23 | 32 | 46% | 0.18 | 1.33 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| harbour | groundswell | 8 | 21.2 | 25 | 41 | 18% | 0.01 | 2.00 | 0.5 | 0.0 | 0.0 | 0 | 0 | 30 | 0.0 |
| behind | steppe-raider | 12 | 21.2 | 0 | 0 | 0% | 0.65 | 2.67 | 0.2 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| ferry | riflemen | 12 | 21.1 | 47 | 65 | 44% | 0.07 | 1.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| through | turtle | 60 | 21.0 | 33 | 54 | 14% | 0.06 | 1.92 | 0.2 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| bridge | riflemen | 60 | 20.8 | 26 | 43 | 13% | 0.07 | 1.78 | 0.5 | 0.0 | 0.0 | 0 | 0 | 20 | 0.0 |
| diver | splinter | 6 | 20.6 | 0 | 0 | 0% | 0.25 | 4.00 | 0.4 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | halberd | 12 | 19.7 | 21 | 35 | 22% | 0.02 | 1.08 | 0.8 | 0.0 | 0.0 | 0 | 0 | 18 | 0.0 |
| bridge-one | steppe-raider | 60 | 19.6 | 9 | 21 | 16% | 0.04 | 1.02 | 1.5 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| ashore | skiff-lancer | 60 | 19.4 | 25 | 37 | 5% | 0.28 | 2.17 | 0.1 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| ferry | gun-truck | 4 | 18.7 | 29 | 36 | 58% | 0.00 | 1.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| built | turtle | 12 | 18.6 | 34 | 51 | 8% | 0.00 | 2.50 | 0.6 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| ferry | skiff-lancer | 4 | 18.0 | 23 | 26 | 54% | 0.05 | 1.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| gate | riflemen | 60 | 17.8 | 27 | 47 | 8% | 0.18 | 0.52 | 0.5 | 0.0 | 0.0 | 0 | 0 | 30 | 0.0 |
| gap | groundswell | 12 | 17.4 | 31 | 47 | 17% | 0.00 | 1.33 | 1.1 | 0.0 | 0.0 | 0 | 0 | 35 | 0.0 |
| gap-both | gun-truck | 12 | 17.3 | 12 | 23 | 22% | 0.04 | 1.00 | 0.4 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| beyond | turtle | 12 | 17.2 | 0 | 0 | 0% | 0.18 | 3.25 | 0.4 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | splinter | 24 | 16.9 | 11 | 19 | 26% | 0.00 | 1.46 | 0.3 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| crowd | halberd | 60 | 16.7 | 27 | 45 | 16% | 0.00 | 0.85 | 0.3 | 0.0 | 0.0 | 0 | 0 | 19 | 0.0 |
| built-on | halberd | 12 | 15.7 | 10 | 18 | 42% | 0.01 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| ferry | steppe-raider | 4 | 15.4 | 23 | 27 | 54% | 0.01 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gap | gun-truck | 12 | 14.9 | 15 | 24 | 20% | 0.02 | 1.00 | 0.4 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| ashore | turtle | 12 | 14.8 | 64 | 93 | 4% | 0.07 | 1.67 | 0.4 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| ferry | riflemen | 4 | 14.5 | 47 | 56 | 46% | 0.01 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| slope | turtle | 12 | 14.3 | 59 | 80 | 11% | 0.00 | 2.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gate | halberd | 12 | 14.3 | 19 | 31 | 17% | 0.00 | 0.83 | 0.1 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| bridge | turtle | 12 | 14.2 | 21 | 32 | 18% | 0.00 | 0.83 | 0.2 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| through | groundswell | 12 | 13.5 | 22 | 32 | 22% | 0.00 | 0.92 | 0.5 | 0.0 | 0.0 | 0 | 0 | 19 | 0.0 |
| harbour | lamplighter | 8 | 13.3 | 16 | 23 | 10% | 0.00 | 2.12 | 0.2 | 0.0 | 0.0 | 0 | 0 | 16 | 0.0 |
| gap | turtle | 12 | 13.3 | 25 | 41 | 6% | 0.08 | 0.58 | 0.4 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| built | halberd | 12 | 13.1 | 27 | 42 | 20% | 0.00 | 0.42 | 0.1 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| flyer | lamplighter | 12 | 13.1 | 0 | 0 | 0% | 0.08 | 1.42 | 0.1 | 2.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| built-on | skiff-lancer | 12 | 12.9 | 5 | 11 | 30% | 0.00 | 0.67 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| bridge | halberd | 12 | 12.5 | 16 | 26 | 18% | 0.00 | 0.83 | 0.2 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| built-on | turtle | 12 | 12.2 | 13 | 20 | 23% | 0.00 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| gap-both | splinter | 12 | 12.0 | 9 | 13 | 28% | 0.00 | 1.08 | 0.2 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| through | gun-truck | 60 | 11.9 | 19 | 29 | 15% | 0.00 | 0.82 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| changes | groundswell | 12 | 11.8 | 14 | 24 | 21% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| built-on | gun-truck | 12 | 11.7 | 7 | 14 | 34% | 0.01 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| changes | splinter | 12 | 10.6 | 4 | 13 | 22% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| changes | lamplighter | 12 | 10.5 | 8 | 17 | 20% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| built-on | steppe-raider | 12 | 10.4 | 5 | 10 | 36% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| built-on | riflemen | 12 | 10.3 | 15 | 22 | 27% | 0.06 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| flyer | riflemen | 12 | 10.2 | 0 | 0 | 0% | 0.44 | 0.67 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | halberd | 12 | 10.2 | 48 | 65 | 14% | 0.00 | 0.83 | 0.1 | 0.0 | 0.0 | 0 | 0 | 21 | 0.0 |
| changes | halberd | 12 | 10.0 | 13 | 23 | 19% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| gap-both | colossus | 2 | 9.5 | 29 | 41 | 11% | 0.02 | 0.50 | 0.2 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| diver | lamplighter | 6 | 9.5 | 0 | 0 | 0% | 0.00 | 2.17 | 0.1 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | lamplighter | 12 | 9.3 | 0 | 0 | 0% | 0.01 | 1.75 | 0.8 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | lamplighter | 12 | 9.1 | 14 | 20 | 20% | 0.00 | 0.42 | 0.4 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| gap | splinter | 12 | 8.7 | 11 | 17 | 15% | 0.00 | 0.67 | 0.3 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| behind | turtle | 12 | 8.6 | 0 | 0 | 0% | 0.01 | 2.00 | 0.1 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | lamplighter | 12 | 8.6 | 16 | 21 | 20% | 0.00 | 0.75 | 0.1 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| changes | gun-truck | 12 | 8.6 | 10 | 18 | 17% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| tide-go | lamplighter | 12 | 8.5 | 0 | 0 | 0% | 0.23 | 1.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 56 | 0.0 |
| bridge-one | turtle | 12 | 8.4 | 24 | 34 | 7% | 0.00 | 0.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| diver | groundswell | 6 | 8.4 | 0 | 0 | 0% | 0.00 | 1.67 | 0.9 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | lamplighter | 12 | 8.0 | 15 | 21 | 17% | 0.00 | 0.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| gap-both | steppe-raider | 12 | 7.8 | 8 | 12 | 15% | 0.00 | 1.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gate | turtle | 12 | 7.8 | 24 | 31 | 6% | 0.00 | 1.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 19 | 0.0 |
| bridge | gun-truck | 12 | 7.7 | 12 | 17 | 13% | 0.00 | 0.83 | 0.1 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| through | turtle | 12 | 7.5 | 32 | 43 | 6% | 0.00 | 0.75 | 0.2 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| gate | gun-truck | 12 | 7.5 | 14 | 21 | 17% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| slope | gun-truck | 12 | 7.4 | 34 | 45 | 12% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| hurry | splinter | 12 | 7.3 | 9 | 13 | 20% | 0.00 | 0.58 | 0.1 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| crowd | splinter | 24 | 7.2 | 9 | 13 | 16% | 0.00 | 0.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| slope | skiff-lancer | 12 | 7.0 | 22 | 29 | 9% | 0.00 | 1.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| changes | steppe-raider | 12 | 7.0 | 6 | 14 | 10% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| flyer | riflemen | 1 | 6.9 | 0 | 0 | 0% | 0.35 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | halberd | 12 | 6.9 | 0 | 0 | 0% | 0.01 | 1.33 | 0.4 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap-both | riflemen | 12 | 6.8 | 26 | 35 | 7% | 0.00 | 0.75 | 0.2 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| behind | skiff-lancer | 1 | 6.8 | 0 | 0 | 0% | 0.33 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | riflemen | 60 | 6.7 | 28 | 41 | 4% | 0.03 | 0.07 | 0.1 | 0.0 | 0.0 | 0 | 0 | 21 | 0.0 |
| gap | steppe-raider | 12 | 6.5 | 9 | 15 | 10% | 0.01 | 0.50 | 0.2 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | groundswell | 12 | 6.4 | 24 | 31 | 12% | 0.00 | 0.67 | 0.1 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| bridge-one | halberd | 12 | 6.4 | 19 | 26 | 10% | 0.00 | 0.50 | 0.1 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| beyond | skiff-lancer | 12 | 5.9 | 0 | 0 | 0% | 0.02 | 1.25 | 0.1 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | gun-truck | 60 | 5.9 | 19 | 26 | 11% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| through | splinter | 24 | 5.8 | 9 | 12 | 17% | 0.00 | 0.33 | 0.4 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| tide-go | turtle | 12 | 5.7 | 0 | 0 | 0% | 0.00 | 1.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 42 | 0.0 |
| through | steppe-raider | 60 | 5.6 | 12 | 17 | 12% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| behind | steppe-raider | 1 | 5.5 | 0 | 0 | 0% | 0.37 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | riflemen | 12 | 5.5 | 40 | 46 | 4% | 0.36 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| hurry | halberd | 12 | 5.3 | 26 | 32 | 15% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| bridge-one | gun-truck | 12 | 5.1 | 13 | 18 | 7% | 0.00 | 0.75 | 0.2 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| built | gun-truck | 12 | 5.1 | 19 | 25 | 12% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| changes | skiff-lancer | 12 | 5.0 | 6 | 13 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| beyond | riflemen | 12 | 4.8 | 0 | 0 | 0% | 0.00 | 0.67 | 0.7 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | turtle | 60 | 4.8 | 32 | 38 | 6% | 0.00 | 1.07 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| gap | skiff-lancer | 12 | 4.7 | 9 | 14 | 1% | 0.03 | 0.58 | 0.1 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| changes | riflemen | 12 | 4.7 | 20 | 29 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| hurry | turtle | 12 | 4.7 | 33 | 36 | 4% | 0.00 | 1.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| hurry | groundswell | 12 | 4.6 | 24 | 30 | 14% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| built | skiff-lancer | 12 | 4.6 | 13 | 17 | 6% | 0.00 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gate | steppe-raider | 12 | 4.6 | 9 | 13 | 12% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| crowd | steppe-raider | 60 | 4.5 | 12 | 17 | 12% | 0.00 | 0.37 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| behind | gun-truck | 12 | 4.5 | 0 | 0 | 0% | 0.07 | 0.75 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | halberd | 12 | 4.4 | 27 | 34 | 10% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| crowd | turtle | 12 | 4.4 | 33 | 36 | 3% | 0.00 | 1.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| gap-both | skiff-lancer | 12 | 4.2 | 8 | 11 | 7% | 0.00 | 0.75 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| changes | shrike | 12 | 4.1 | 4 | 11 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| hurry | skiff-lancer | 12 | 4.1 | 12 | 15 | 7% | 0.00 | 0.92 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | splinter | 12 | 4.1 | 9 | 12 | 14% | 0.00 | 0.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| behind | riflemen | 12 | 4.1 | 0 | 0 | 0% | 0.07 | 0.25 | 0.6 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | splinter | 1 | 4.1 | 2 | 9 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | shrike | 1 | 4.0 | 4 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | turtle | 12 | 4.0 | 15 | 23 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| changes | skiff-lancer | 1 | 4.0 | 5 | 12 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | steppe-raider | 1 | 3.9 | 5 | 11 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | lamplighter | 1 | 3.7 | 4 | 10 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | skiff-lancer | 12 | 3.7 | 24 | 28 | 0% | 0.04 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| bridge | skiff-lancer | 12 | 3.5 | 8 | 11 | 12% | 0.00 | 0.33 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| changes | gun-truck | 1 | 3.5 | 7 | 13 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | colossus | 2 | 3.5 | 26 | 36 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | shrike | 6 | 3.4 | 0 | 0 | 0% | 0.00 | 0.83 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | halberd | 12 | 3.4 | 0 | 0 | 0% | 0.00 | 0.83 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | turtle | 12 | 3.4 | 35 | 40 | 3% | 0.00 | 0.83 | 0.0 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| edge | halberd | 12 | 3.3 | 0 | 0 | 0% | 0.00 | 0.67 | 0.1 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | groundswell | 1 | 3.2 | 8 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | kestrel | 60 | 3.2 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 1.6 |
| beyond | shrike | 12 | 3.2 | 0 | 0 | 0% | 0.00 | 0.67 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | steppe-raider | 12 | 3.1 | 0 | 0 | 0% | 0.00 | 0.67 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | halberd | 1 | 3.1 | 10 | 16 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | splinter | 12 | 3.1 | 0 | 0 | 0% | 0.00 | 0.58 | 0.1 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | colossus | 2 | 3.0 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | steppe-raider | 12 | 3.0 | 22 | 27 | 9% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gate | skiff-lancer | 12 | 3.0 | 9 | 11 | 2% | 0.00 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| through | halberd | 12 | 3.0 | 26 | 31 | 9% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| tide-go | halberd | 12 | 3.0 | 0 | 0 | 0% | 0.02 | 0.67 | 0.0 | 0.0 | 0.0 | 0 | 0 | 31 | 0.0 |
| slope | riflemen | 12 | 2.8 | 72 | 87 | 9% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| changes | turtle | 1 | 2.8 | 13 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | gun-truck | 12 | 2.8 | 19 | 23 | 13% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| flyer | kestrel | 12 | 2.8 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 1.4 |
| wall | shrike | 12 | 2.7 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | skiff-lancer | 60 | 2.7 | 12 | 15 | 4% | 0.00 | 0.67 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| behind | gun-truck | 1 | 2.7 | 0 | 0 | 0% | 0.07 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | splinter | 12 | 2.6 | 0 | 0 | 0% | 0.04 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 58 | 0.0 |
| built-on | colossus | 2 | 2.5 | 20 | 25 | 10% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| edge | skiff-lancer | 12 | 2.4 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | turtle | 12 | 2.3 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 14 | 0.0 |
| through | skiff-lancer | 60 | 2.3 | 12 | 15 | 5% | 0.00 | 0.57 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| slope | colossus | 1 | 2.2 | 84 | 96 | 13% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | skiff-lancer | 12 | 2.2 | 9 | 12 | 4% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | gun-truck | 12 | 2.2 | 19 | 23 | 7% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| changes | riflemen | 1 | 2.1 | 20 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | steppe-raider | 12 | 2.1 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | gun-truck | 12 | 2.0 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 26 | 0.0 |
| crowd | skiff-lancer | 12 | 2.0 | 12 | 15 | 3% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| flyer | lamplighter | 1 | 2.0 | 0 | 0 | 0% | 0.13 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 60 | 2.0 | 10 | 12 | 5% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| bridge-one | colossus | 2 | 2.0 | 42 | 45 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | skiff-lancer | 12 | 2.0 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 45 | 0.0 |
| changes | colossus | 1 | 2.0 | 20 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | halberd | 1 | 1.9 | 46 | 53 | 13% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | splinter | 12 | 1.8 | 8 | 10 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| slope | turtle | 1 | 1.7 | 57 | 64 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | skiff-lancer | 12 | 1.7 | 12 | 13 | 1% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| crowd | kestrel | 60 | 1.7 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.9 |
| harbour | splinter | 8 | 1.7 | 10 | 12 | 2% | 0.00 | 0.38 | 0.1 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| over | skiff-lancer | 12 | 1.7 | 13 | 14 | 0% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| slope | steppe-raider | 1 | 1.7 | 22 | 25 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | longlight | 2 | 1.7 | 21 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | splinter | 12 | 1.7 | 0 | 0 | 0% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 77 | 0.0 |
| slope | gun-truck | 1 | 1.7 | 33 | 38 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | longlight | 1 | 1.7 | 21 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | splinter | 1 | 1.6 | 0 | 0 | 0% | 0.11 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | skiff-lancer | 1 | 1.6 | 22 | 24 | 11% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | riflemen | 1 | 1.6 | 71 | 79 | 11% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge | steppe-raider | 12 | 1.5 | 8 | 10 | 8% | 0.00 | 0.17 | 0.1 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | gun-truck | 12 | 1.5 | 18 | 21 | 6% | 0.00 | 0.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide | groundswell | 12 | 1.4 | 0 | 0 | 0% | 0.00 | 0.17 | 0.4 | 0.0 | 0.0 | 0 | 0 | 86 | 0.0 |
| edge | turtle | 12 | 1.4 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | riflemen | 12 | 1.4 | 30 | 37 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| behind | halberd | 1 | 1.4 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.5 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | halberd | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 19 | 0.0 |
| tide | riflemen | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 25 | 0.0 |
| hurry | steppe-raider | 12 | 1.3 | 12 | 14 | 10% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| built | steppe-raider | 12 | 1.3 | 13 | 16 | 6% | 0.01 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| beyond | halberd | 1 | 1.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | colossus | 1 | 1.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | colossus | 1 | 1.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | kestrel | 12 | 1.0 | 2 | 2 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.5 |
| bridge | colossus | 2 | 1.0 | 28 | 34 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| tide | lamplighter | 12 | 1.0 | 0 | 0 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 77 | 0.0 |
| wall | skiff-lancer | 12 | 1.0 | 0 | 0 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | gun-truck | 12 | 1.0 | 20 | 23 | 6% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| ashore | turtle | 1 | 0.9 | 62 | 72 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | riflemen | 1 | 0.9 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | longlight | 1 | 0.9 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | splinter | 1 | 0.8 | 8 | 9 | 8% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | riflemen | 60 | 0.8 | 40 | 46 | 5% | 0.00 | 0.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| through | kestrel | 12 | 0.8 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.4 |
| behind | colossus | 2 | 0.8 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | longlight | 2 | 0.8 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | kestrel | 12 | 0.7 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.4 |
| gate | riflemen | 12 | 0.7 | 27 | 33 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| through | steppe-raider | 12 | 0.7 | 12 | 14 | 5% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| bridge | riflemen | 12 | 0.7 | 26 | 28 | 2% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | riflemen | 60 | 0.6 | 39 | 45 | 4% | 0.00 | 0.12 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| edge | colossus | 2 | 0.6 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | turtle | 1 | 0.6 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | halberd | 12 | 0.6 | 28 | 32 | 7% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| beyond | longlight | 2 | 0.5 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | longlight | 1 | 0.4 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | colossus | 2 | 0.4 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | steppe-raider | 12 | 0.3 | 12 | 13 | 4% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| over | steppe-raider | 12 | 0.3 | 13 | 14 | 4% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | shrike | 60 | 0.3 | 9 | 11 | 3% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | riflemen | 12 | 0.3 | 40 | 43 | 1% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| edge | shrike | 12 | 0.3 | 0 | 0 | 0% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | riflemen | 1 | 0.3 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | colossus | 1 | 0.3 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | kestrel | 12 | 0.2 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.1 |
| built | colossus | 2 | 0.2 | 51 | 52 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| built-on | longlight | 2 | 0.2 | 17 | 20 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | turtle | 1 | 0.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | shrike | 1 | 0.1 | 7 | 7 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | longlight | 1 | 0.1 | 41 | 39 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | longlight | 1 | 0.1 | 85 | 87 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | longlight | 2 | 0.1 | 85 | 87 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| hurry | skiff-lancer | 1 | 0.1 | 12 | 13 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | steppe-raider | 12 | 0.1 | 8 | 10 | 4% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| crowd | riflemen | 12 | 0.0 | 40 | 43 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| built | riflemen | 12 | 0.0 | 42 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| bridge-one | riflemen | 12 | 0.0 | 28 | 32 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| start | halberd | 1 | 0.0 | 19 | 19 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | colossus | 1 | 0.0 | 37 | 37 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | gun-truck | 1 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | steppe-raider | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | skiff-lancer | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | turtle | 1 | 0.0 | 24 | 24 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | riflemen | 1 | 0.0 | 27 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | splinter | 1 | 0.0 | 10 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | lamplighter | 1 | 0.0 | 16 | 16 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | groundswell | 1 | 0.0 | 26 | 25 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | kestrel | 1 | 0.0 | 4 | 2 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | halberd | 1 | 0.0 | 25 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | colossus | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | colossus | 2 | 0.0 | 52 | 55 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | gun-truck | 1 | 0.0 | 18 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | steppe-raider | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | skiff-lancer | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | turtle | 1 | 0.0 | 32 | 32 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | riflemen | 1 | 0.0 | 40 | 40 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | splinter | 1 | 0.0 | 9 | 8 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | lamplighter | 1 | 0.0 | 14 | 14 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | groundswell | 1 | 0.0 | 21 | 21 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 1 | 0.0 | 9 | 9 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 12 | 0.0 | 10 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | kestrel | 1 | 0.0 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | longlight | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | colossus | 2 | 0.0 | 89 | 88 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 24 | 0.0 |
| over | halberd | 1 | 0.0 | 28 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | colossus | 1 | 0.0 | 50 | 49 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | colossus | 2 | 0.0 | 53 | 53 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| over | gun-truck | 1 | 0.0 | 20 | 20 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | steppe-raider | 1 | 0.0 | 13 | 13 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | skiff-lancer | 1 | 0.0 | 13 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | turtle | 1 | 0.0 | 34 | 34 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | riflemen | 1 | 0.0 | 42 | 42 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | riflemen | 12 | 0.0 | 42 | 44 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| over | longlight | 1 | 0.0 | 47 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | longlight | 2 | 0.0 | 47 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| bridge | longlight | 2 | 0.0 | 30 | 30 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | longlight | 2 | 0.0 | 32 | 32 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gate | colossus | 2 | 0.0 | 40 | 43 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gate | longlight | 2 | 0.0 | 30 | 29 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gap | halberd | 1 | 0.0 | 19 | 19 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | colossus | 1 | 0.0 | 35 | 34 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | colossus | 2 | 0.0 | 44 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gap | gun-truck | 1 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | steppe-raider | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | skiff-lancer | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | turtle | 1 | 0.0 | 24 | 23 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | riflemen | 1 | 0.0 | 29 | 29 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | splinter | 1 | 0.0 | 11 | 10 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | lamplighter | 1 | 0.0 | 18 | 18 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | groundswell | 1 | 0.0 | 27 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | colossus | 2 | 0.0 | 45 | 50 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| through | shrike | 12 | 0.0 | 9 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | longlight | 2 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| built | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| harbour | splinter | 2 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| harbour | lamplighter | 2 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| harbour | groundswell | 2 | 0.0 | 21 | 21 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 76 | 0.0 |
| tide | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 19 | 0.0 |
| tide | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 26 | 0.0 |
| tide | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | skiff-lancer | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| tide | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| tide-go | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide-go | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| tide-go | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | skiff-lancer | 1 | 0.0 | 24 | 23 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| sortie | kestrel | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| sortie | kestrel | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | splinter | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | lamplighter | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | groundswell | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | longlight | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | longlight | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | groundswell | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | longlight | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | longlight | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | kestrel | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | halberd | 1 | 0.0 | 25 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | colossus | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | colossus | 2 | 0.0 | 52 | 55 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | gun-truck | 1 | 0.0 | 18 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | steppe-raider | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | turtle | 1 | 0.0 | 32 | 33 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | riflemen | 1 | 0.0 | 40 | 41 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | lamplighter | 1 | 0.0 | 14 | 14 | 4% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | groundswell | 1 | 0.0 | 21 | 22 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | shrike | 1 | 0.0 | 9 | 9 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | shrike | 12 | 0.0 | 10 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| hurry | kestrel | 1 | 0.0 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | longlight | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | kestrel | 1 | 0.0 | 1 | 1 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |

## All of them before

| Drill | Unit | How many | Silly | Free way, s | Took, s | Too far | Turns on the spot | Back and forth | Stood, s | No shot, s | Wrong water, s | Drowned | Never came | First to last, s | One in the other, s |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| bridge | turtle | 60 | 472.4 | 25 | 179 | 336% | 0.77 | 61.53 | 5.0 | 0.0 | 0.0 | 0 | 0 | 109 | 0.0 |
| bridge | halberd | 60 | 407.9 | 19 | 139 | 343% | 0.46 | 48.50 | 3.3 | 0.0 | 0.0 | 0 | 0 | 44 | 0.0 |
| gap | turtle | 60 | 383.2 | 30 | 201 | 235% | 0.40 | 50.32 | 3.6 | 0.0 | 0.0 | 0 | 0 | 73 | 0.0 |
| gap | halberd | 60 | 303.8 | 23 | 128 | 229% | 0.18 | 38.57 | 2.2 | 0.0 | 0.0 | 0 | 0 | 50 | 0.0 |
| bridge | gun-truck | 60 | 219.3 | 13 | 68 | 233% | 0.38 | 25.83 | 0.8 | 0.0 | 0.0 | 0 | 0 | 34 | 0.0 |
| gate | turtle | 60 | 192.6 | 27 | 103 | 113% | 0.30 | 26.67 | 1.3 | 0.0 | 0.0 | 0 | 0 | 29 | 0.0 |
| ashore | turtle | 60 | 174.5 | 63 | 174 | 53% | 1.24 | 25.37 | 4.8 | 0.0 | 0.0 | 0 | 0 | 24 | 0.0 |
| bridge-one | turtle | 60 | 172.5 | 29 | 97 | 100% | 0.28 | 24.92 | 0.9 | 0.0 | 0.0 | 0 | 0 | 28 | 0.0 |
| through | turtle | 60 | 168.7 | 35 | 113 | 88% | 0.57 | 23.48 | 2.2 | 0.0 | 0.0 | 0 | 0 | 37 | 0.0 |
| bridge-one | halberd | 60 | 161.1 | 23 | 86 | 101% | 0.24 | 19.98 | 1.1 | 0.0 | 0.0 | 0 | 0 | 31 | 0.0 |
| gap-both | turtle | 12 | 153.0 | 22 | 89 | 110% | 0.34 | 12.00 | 8.0 | 0.0 | 0.0 | 0 | 0 | 58 | 0.0 |
| gap | gun-truck | 60 | 152.3 | 16 | 66 | 139% | 0.15 | 17.25 | 1.0 | 0.0 | 0.0 | 0 | 0 | 34 | 0.0 |
| harbour | groundswell | 8 | 148.9 | 25 | 95 | 131% | 0.10 | 14.12 | 4.2 | 0.0 | 0.0 | 0 | 0 | 39 | 0.0 |
| tide-go | groundswell | 12 | 144.1 | 0 | 0 | 0% | 0.12 | 9.58 | 0.0 | 0.0 | 34.6 | 0 | 0 | 161 | 0.0 |
| gate | halberd | 60 | 142.4 | 22 | 74 | 99% | 0.10 | 18.02 | 0.7 | 0.0 | 0.0 | 0 | 0 | 18 | 0.0 |
| gap-both | halberd | 12 | 123.2 | 18 | 71 | 88% | 0.33 | 9.58 | 4.8 | 0.0 | 0.0 | 0 | 0 | 31 | 0.0 |
| gap | skiff-lancer | 60 | 100.4 | 11 | 39 | 114% | 0.20 | 11.00 | 0.2 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| gap-both | lamplighter | 12 | 97.6 | 15 | 55 | 94% | 0.07 | 8.58 | 2.0 | 0.0 | 0.0 | 0 | 0 | 28 | 0.0 |
| gap-both | groundswell | 12 | 94.8 | 24 | 71 | 94% | 0.02 | 8.00 | 2.8 | 0.0 | 0.0 | 0 | 0 | 80 | 0.0 |
| ferry | turtle | 12 | 94.0 | 41 | 108 | 90% | 0.91 | 5.92 | 3.1 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| crowd | turtle | 60 | 89.6 | 38 | 86 | 43% | 0.14 | 13.13 | 0.8 | 0.0 | 0.0 | 0 | 1 | 30 | 0.0 |
| bridge | steppe-raider | 60 | 87.3 | 8 | 28 | 125% | 0.20 | 9.33 | 0.1 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| bridge | skiff-lancer | 60 | 84.7 | 9 | 30 | 98% | 0.27 | 9.63 | 0.3 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gap | steppe-raider | 60 | 74.0 | 11 | 31 | 93% | 0.15 | 8.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| bridge-one | gun-truck | 60 | 73.3 | 15 | 46 | 54% | 0.26 | 7.45 | 0.3 | 0.0 | 0.0 | 0 | 0 | 20 | 0.0 |
| gate | gun-truck | 60 | 72.7 | 15 | 43 | 63% | 0.17 | 7.70 | 0.2 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| through | halberd | 60 | 69.2 | 28 | 64 | 44% | 0.09 | 8.55 | 0.6 | 0.0 | 0.0 | 0 | 0 | 27 | 0.0 |
| gap | groundswell | 12 | 66.2 | 33 | 75 | 45% | 0.02 | 8.00 | 0.7 | 0.0 | 0.0 | 0 | 0 | 42 | 0.0 |
| tide-go | lamplighter | 12 | 62.3 | 0 | 0 | 0% | 0.17 | 6.17 | 0.0 | 0.0 | 11.7 | 0 | 0 | 154 | 0.0 |
| through | groundswell | 12 | 62.0 | 24 | 64 | 55% | 0.01 | 4.17 | 1.4 | 0.0 | 0.0 | 0 | 0 | 62 | 0.0 |
| gap-both | gun-truck | 12 | 59.9 | 13 | 33 | 56% | 0.08 | 6.42 | 1.4 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| wall | turtle | 12 | 57.1 | 0 | 0 | 0% | 0.01 | 13.42 | 1.5 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge | turtle | 12 | 52.2 | 22 | 56 | 39% | 0.04 | 1.08 | 5.4 | 0.0 | 0.0 | 0 | 0 | 28 | 0.0 |
| gap | halberd | 12 | 51.7 | 22 | 46 | 42% | 0.02 | 5.33 | 0.9 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| gap | turtle | 12 | 47.0 | 27 | 63 | 19% | 0.08 | 3.83 | 2.1 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| bridge-one | skiff-lancer | 60 | 46.7 | 10 | 26 | 46% | 0.12 | 5.45 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| ferry | skiff-lancer | 12 | 44.7 | 23 | 37 | 68% | 0.47 | 3.25 | 0.2 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| gate | skiff-lancer | 60 | 44.6 | 10 | 25 | 46% | 0.10 | 5.17 | 0.1 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| crowd | halberd | 60 | 40.8 | 29 | 65 | 21% | 0.07 | 3.57 | 0.1 | 0.0 | 0.0 | 0 | 0 | 20 | 0.0 |
| bridge | halberd | 12 | 40.1 | 17 | 38 | 32% | 0.06 | 2.75 | 2.2 | 0.0 | 0.0 | 0 | 0 | 21 | 0.0 |
| gate | steppe-raider | 60 | 40.0 | 10 | 24 | 49% | 0.08 | 4.15 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| bridge-one | steppe-raider | 60 | 39.3 | 10 | 26 | 41% | 0.18 | 3.82 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| harbour | lamplighter | 8 | 39.2 | 16 | 38 | 39% | 0.02 | 2.12 | 2.0 | 0.0 | 0.0 | 0 | 0 | 27 | 0.0 |
| changes | groundswell | 12 | 39.0 | 15 | 45 | 54% | 0.00 | 0.00 | 0.2 | 0.0 | 0.0 | 0 | 0 | 33 | 0.0 |
| built-on | halberd | 12 | 38.6 | 12 | 28 | 58% | 0.05 | 2.42 | 0.8 | 0.0 | 0.0 | 0 | 0 | 15 | 0.0 |
| ashore | turtle | 12 | 38.4 | 63 | 113 | 9% | 0.41 | 2.75 | 3.5 | 0.0 | 0.0 | 0 | 0 | 31 | 0.0 |
| behind | skiff-lancer | 12 | 37.0 | 0 | 0 | 0% | 0.47 | 7.17 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | skiff-lancer | 60 | 36.4 | 24 | 39 | 14% | 0.30 | 5.22 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| ferry | halberd | 12 | 35.6 | 36 | 62 | 57% | 0.11 | 1.83 | 1.0 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| gap-both | skiff-lancer | 12 | 34.9 | 8 | 18 | 42% | 0.06 | 4.42 | 0.2 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gap | lamplighter | 12 | 33.9 | 19 | 40 | 33% | 0.00 | 2.42 | 0.2 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| gap | riflemen | 60 | 33.8 | 33 | 68 | 12% | 0.20 | 2.20 | 0.9 | 0.0 | 0.0 | 0 | 0 | 22 | 0.0 |
| ferry | turtle | 4 | 32.7 | 41 | 64 | 65% | 0.18 | 1.50 | 0.1 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| built | halberd | 12 | 31.8 | 28 | 51 | 21% | 0.00 | 2.92 | 1.3 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| hurry | groundswell | 12 | 30.9 | 27 | 48 | 23% | 0.00 | 3.33 | 0.2 | 0.0 | 0.0 | 0 | 0 | 20 | 0.0 |
| ferry | halberd | 4 | 30.0 | 35 | 50 | 66% | 0.04 | 2.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | gun-truck | 60 | 29.4 | 21 | 42 | 18% | 0.07 | 2.13 | 0.1 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| ferry | gun-truck | 12 | 29.1 | 29 | 47 | 50% | 0.23 | 1.17 | 0.5 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| crowd | skiff-lancer | 60 | 26.8 | 14 | 24 | 23% | 0.05 | 3.55 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| bridge | colossus | 2 | 26.2 | 28 | 46 | 25% | 0.00 | 0.50 | 4.8 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| beyond | turtle | 12 | 25.6 | 0 | 0 | 0% | 0.00 | 6.17 | 0.1 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | groundswell | 12 | 25.1 | 26 | 49 | 20% | 0.00 | 1.83 | 0.1 | 0.0 | 0.0 | 0 | 0 | 16 | 0.0 |
| gap-both | colossus | 2 | 25.1 | 28 | 46 | 27% | 0.00 | 0.00 | 5.2 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| gap-both | steppe-raider | 12 | 24.9 | 8 | 17 | 34% | 0.09 | 2.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| changes | turtle | 12 | 24.7 | 18 | 42 | 15% | 0.00 | 0.00 | 0.9 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| bridge-one | halberd | 12 | 23.8 | 20 | 37 | 20% | 0.00 | 1.83 | 0.1 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| through | skiff-lancer | 60 | 23.5 | 13 | 23 | 19% | 0.04 | 3.23 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| gate | riflemen | 60 | 23.4 | 30 | 60 | 11% | 0.18 | 0.50 | 0.5 | 0.0 | 0.0 | 0 | 0 | 22 | 0.0 |
| gate | turtle | 12 | 23.4 | 25 | 45 | 13% | 0.06 | 1.50 | 0.7 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | turtle | 12 | 22.1 | 33 | 50 | 12% | 0.05 | 2.83 | 0.6 | 0.0 | 0.0 | 0 | 0 | 16 | 0.0 |
| through | gun-truck | 60 | 22.1 | 20 | 35 | 17% | 0.04 | 1.83 | 0.2 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| gate | halberd | 12 | 21.1 | 20 | 35 | 23% | 0.02 | 1.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| behind | steppe-raider | 12 | 21.0 | 0 | 0 | 0% | 0.21 | 4.33 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | halberd | 12 | 21.0 | 0 | 0 | 0% | 0.06 | 4.75 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | gun-truck | 12 | 20.9 | 15 | 26 | 22% | 0.05 | 1.92 | 0.4 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| ferry | gun-truck | 4 | 20.6 | 29 | 37 | 59% | 0.02 | 1.25 | 0.1 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| ferry | steppe-raider | 12 | 20.1 | 23 | 30 | 44% | 0.24 | 1.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| hurry | lamplighter | 12 | 19.8 | 17 | 28 | 26% | 0.00 | 1.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| through | lamplighter | 12 | 19.8 | 15 | 25 | 26% | 0.00 | 1.25 | 1.3 | 0.0 | 0.0 | 0 | 0 | 11 | 0.0 |
| behind | shrike | 12 | 19.7 | 0 | 0 | 0% | 0.12 | 4.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ferry | riflemen | 12 | 19.3 | 47 | 63 | 44% | 0.07 | 1.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| bridge | riflemen | 60 | 19.3 | 27 | 47 | 11% | 0.07 | 1.25 | 0.4 | 0.0 | 0.0 | 0 | 0 | 28 | 0.0 |
| bridge-one | turtle | 12 | 18.1 | 25 | 41 | 12% | 0.01 | 1.75 | 0.4 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| built-on | turtle | 12 | 18.0 | 14 | 28 | 24% | 0.04 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| flyer | lamplighter | 12 | 17.9 | 0 | 0 | 0% | 0.08 | 2.75 | 0.0 | 1.9 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | colossus | 2 | 17.9 | 44 | 62 | 17% | 0.00 | 0.00 | 5.1 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| gap | splinter | 24 | 17.7 | 11 | 23 | 20% | 0.04 | 1.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| flyer | kestrel | 12 | 16.9 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 8.5 |
| ferry | skiff-lancer | 4 | 16.5 | 23 | 26 | 53% | 0.09 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| gap-both | splinter | 12 | 16.2 | 9 | 16 | 30% | 0.00 | 1.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| slope | turtle | 12 | 15.6 | 59 | 84 | 10% | 0.00 | 1.42 | 1.5 | 0.0 | 0.0 | 0 | 0 | 24 | 0.0 |
| bridge-one | riflemen | 60 | 15.6 | 32 | 57 | 7% | 0.02 | 0.42 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| crowd | lamplighter | 12 | 15.4 | 16 | 27 | 22% | 0.00 | 1.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| built-on | gun-truck | 12 | 15.0 | 8 | 16 | 37% | 0.03 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| crowd | steppe-raider | 60 | 15.0 | 13 | 23 | 14% | 0.04 | 1.32 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| ferry | steppe-raider | 4 | 14.7 | 23 | 27 | 54% | 0.03 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| bridge | gun-truck | 12 | 14.6 | 12 | 20 | 20% | 0.04 | 1.08 | 0.5 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| ferry | riflemen | 4 | 14.5 | 47 | 56 | 46% | 0.01 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| changes | halberd | 12 | 14.2 | 13 | 27 | 22% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| hurry | turtle | 12 | 14.1 | 35 | 50 | 8% | 0.00 | 1.42 | 1.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| built-on | riflemen | 12 | 13.7 | 17 | 26 | 27% | 0.10 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| gap | steppe-raider | 12 | 13.5 | 10 | 16 | 19% | 0.01 | 1.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| beyond | lamplighter | 12 | 13.5 | 0 | 0 | 0% | 0.00 | 3.25 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| built-on | steppe-raider | 12 | 13.3 | 5 | 12 | 36% | 0.03 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| gap | skiff-lancer | 12 | 13.0 | 10 | 18 | 8% | 0.02 | 1.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| built-on | skiff-lancer | 12 | 12.5 | 5 | 14 | 28% | 0.01 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| over | turtle | 12 | 12.4 | 36 | 52 | 7% | 0.00 | 1.25 | 0.6 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| flyer | riflemen | 12 | 12.0 | 0 | 0 | 0% | 0.44 | 1.00 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | lamplighter | 12 | 11.8 | 8 | 20 | 19% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| gate | gun-truck | 12 | 11.1 | 14 | 23 | 17% | 0.03 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| built | turtle | 12 | 10.9 | 35 | 50 | 6% | 0.01 | 0.67 | 1.3 | 0.0 | 0.0 | 0 | 0 | 17 | 0.0 |
| crowd | splinter | 24 | 10.8 | 9 | 16 | 19% | 0.00 | 0.79 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| through | skiff-lancer | 12 | 10.6 | 13 | 18 | 12% | 0.03 | 1.58 | 0.2 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| changes | gun-truck | 12 | 10.4 | 9 | 20 | 18% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| diver | splinter | 6 | 10.4 | 0 | 0 | 0% | 0.16 | 2.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | riflemen | 60 | 9.5 | 42 | 62 | 6% | 0.01 | 0.60 | 0.2 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| diver | lamplighter | 6 | 9.4 | 0 | 0 | 0% | 0.00 | 2.17 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | groundswell | 6 | 9.1 | 0 | 0 | 0% | 0.00 | 2.17 | 0.1 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | splinter | 12 | 9.1 | 5 | 14 | 14% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| hurry | splinter | 12 | 9.1 | 9 | 15 | 22% | 0.02 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| through | steppe-raider | 60 | 8.8 | 13 | 19 | 13% | 0.00 | 1.10 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| ashore | skiff-lancer | 12 | 8.7 | 24 | 29 | 2% | 0.05 | 1.83 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| crowd | splinter | 12 | 8.5 | 9 | 15 | 20% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| hurry | halberd | 12 | 8.5 | 28 | 37 | 13% | 0.00 | 0.67 | 0.1 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| through | splinter | 24 | 8.1 | 9 | 14 | 18% | 0.00 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gap | splinter | 12 | 7.9 | 11 | 17 | 16% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| built | gun-truck | 12 | 7.8 | 20 | 28 | 12% | 0.01 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| behind | turtle | 12 | 7.3 | 0 | 0 | 0% | 0.00 | 1.75 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | turtle | 12 | 7.1 | 35 | 45 | 5% | 0.00 | 1.00 | 0.2 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| crowd | gun-truck | 12 | 7.0 | 19 | 27 | 9% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| flyer | riflemen | 1 | 6.9 | 0 | 0 | 0% | 0.35 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | skiff-lancer | 1 | 6.8 | 0 | 0 | 0% | 0.33 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | halberd | 12 | 6.5 | 28 | 38 | 8% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| over | halberd | 12 | 6.5 | 29 | 38 | 11% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| slope | halberd | 12 | 6.3 | 47 | 61 | 14% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 15 | 0.0 |
| bridge-one | gun-truck | 12 | 6.2 | 14 | 21 | 11% | 0.01 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| bridge | skiff-lancer | 12 | 6.2 | 8 | 11 | 8% | 0.01 | 1.08 | 0.3 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| behind | riflemen | 12 | 6.2 | 0 | 0 | 0% | 0.03 | 1.08 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | skiff-lancer | 12 | 6.0 | 6 | 15 | 4% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gate | steppe-raider | 12 | 5.8 | 9 | 14 | 12% | 0.02 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide-go | turtle | 12 | 5.8 | 0 | 0 | 0% | 0.03 | 1.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 14 | 0.0 |
| changes | steppe-raider | 12 | 5.8 | 6 | 14 | 8% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| beyond | halberd | 12 | 5.6 | 0 | 0 | 0% | 0.00 | 1.25 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | steppe-raider | 1 | 5.5 | 0 | 0 | 0% | 0.37 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | skiff-lancer | 12 | 5.4 | 0 | 0 | 0% | 0.00 | 1.25 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | riflemen | 12 | 5.1 | 31 | 42 | 3% | 0.02 | 0.17 | 0.1 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| behind | gun-truck | 12 | 5.0 | 0 | 0 | 0% | 0.07 | 0.83 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| harbour | splinter | 8 | 4.7 | 10 | 14 | 3% | 0.00 | 0.62 | 0.5 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| diver | shrike | 6 | 4.7 | 0 | 0 | 0% | 0.00 | 1.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | riflemen | 12 | 4.6 | 21 | 30 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| over | gun-truck | 12 | 4.5 | 21 | 28 | 8% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| beyond | riflemen | 12 | 4.3 | 0 | 0 | 0% | 0.00 | 0.83 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | groundswell | 12 | 4.3 | 0 | 0 | 0% | 0.00 | 0.83 | 0.5 | 0.0 | 0.0 | 0 | 0 | 39 | 0.0 |
| tide-go | halberd | 12 | 4.2 | 0 | 0 | 0% | 0.00 | 0.75 | 0.0 | 0.0 | 0.4 | 0 | 0 | 20 | 0.0 |
| changes | shrike | 12 | 4.1 | 4 | 11 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| tide-go | splinter | 12 | 4.1 | 0 | 0 | 0% | 0.01 | 1.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 68 | 0.0 |
| changes | splinter | 1 | 4.1 | 2 | 9 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | gun-truck | 12 | 4.1 | 34 | 43 | 8% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 14 | 0.0 |
| beyond | shrike | 12 | 4.0 | 0 | 0 | 0% | 0.00 | 0.92 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | shrike | 1 | 4.0 | 4 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | colossus | 2 | 4.0 | 26 | 36 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | skiff-lancer | 1 | 4.0 | 5 | 12 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| built | skiff-lancer | 12 | 3.9 | 13 | 18 | 6% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | riflemen | 60 | 3.9 | 41 | 52 | 5% | 0.00 | 0.30 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| changes | steppe-raider | 1 | 3.9 | 5 | 11 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | kestrel | 60 | 3.9 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 1.9 |
| through | halberd | 12 | 3.8 | 26 | 32 | 8% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| changes | lamplighter | 1 | 3.7 | 4 | 10 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | gun-truck | 1 | 3.5 | 7 | 13 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | gun-truck | 12 | 3.4 | 20 | 25 | 10% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| hurry | riflemen | 12 | 3.3 | 41 | 47 | 3% | 0.20 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| gap-both | riflemen | 12 | 3.2 | 27 | 33 | 5% | 0.00 | 0.42 | 0.1 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| changes | groundswell | 1 | 3.2 | 8 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | halberd | 1 | 3.1 | 10 | 16 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | steppe-raider | 12 | 3.0 | 0 | 0 | 0% | 0.00 | 0.67 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | halberd | 12 | 3.0 | 0 | 0 | 0% | 0.00 | 0.75 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | skiff-lancer | 12 | 3.0 | 13 | 17 | 6% | 0.02 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| slope | steppe-raider | 12 | 2.9 | 22 | 27 | 9% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| through | splinter | 12 | 2.9 | 9 | 11 | 14% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| beyond | splinter | 12 | 2.8 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | turtle | 1 | 2.8 | 13 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | kestrel | 60 | 2.8 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 1.4 |
| beyond | colossus | 2 | 2.7 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | gun-truck | 1 | 2.7 | 0 | 0 | 0% | 0.07 | 0.00 | 0.0 | 0.6 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | shrike | 12 | 2.6 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| built-on | colossus | 2 | 2.5 | 20 | 25 | 10% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| slope | riflemen | 12 | 2.5 | 72 | 87 | 5% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| edge | halberd | 12 | 2.4 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | steppe-raider | 12 | 2.3 | 0 | 0 | 0% | 0.00 | 0.58 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | colossus | 1 | 2.2 | 84 | 96 | 13% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | skiff-lancer | 12 | 2.2 | 22 | 27 | 5% | 0.00 | 0.17 | 0.4 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| changes | riflemen | 1 | 2.1 | 20 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge | steppe-raider | 12 | 2.1 | 8 | 9 | 6% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| flyer | lamplighter | 1 | 2.0 | 0 | 0 | 0% | 0.13 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 60 | 2.0 | 10 | 12 | 5% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| bridge-one | colossus | 2 | 2.0 | 42 | 46 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | turtle | 12 | 2.0 | 0 | 0 | 0% | 0.00 | 0.50 | 0.0 | 0.0 | 0.0 | 0 | 0 | 16 | 0.0 |
| changes | colossus | 1 | 2.0 | 20 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | halberd | 1 | 1.9 | 46 | 53 | 13% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gate | skiff-lancer | 12 | 1.9 | 9 | 13 | 2% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| slope | turtle | 1 | 1.7 | 57 | 64 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | steppe-raider | 1 | 1.7 | 22 | 25 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | longlight | 2 | 1.7 | 21 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | halberd | 12 | 1.7 | 0 | 0 | 0% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 24 | 0.0 |
| crowd | skiff-lancer | 12 | 1.7 | 13 | 16 | 4% | 0.00 | 0.42 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| slope | gun-truck | 1 | 1.7 | 33 | 38 | 12% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | longlight | 1 | 1.7 | 21 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | skiff-lancer | 1 | 1.6 | 22 | 24 | 11% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | riflemen | 1 | 1.6 | 71 | 79 | 11% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gate | riflemen | 12 | 1.4 | 28 | 34 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| behind | halberd | 1 | 1.4 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.5 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | steppe-raider | 12 | 1.3 | 9 | 12 | 6% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| through | steppe-raider | 12 | 1.3 | 12 | 15 | 4% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide | riflemen | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 25 | 0.0 |
| tide-go | gun-truck | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 15 | 0.0 |
| edge | skiff-lancer | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | skiff-lancer | 12 | 1.3 | 0 | 0 | 0% | 0.00 | 0.33 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | halberd | 1 | 1.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | colossus | 1 | 1.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.4 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | steppe-raider | 12 | 1.2 | 13 | 15 | 7% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| through | gun-truck | 12 | 1.1 | 19 | 23 | 6% | 0.00 | 0.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| behind | colossus | 1 | 1.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | skiff-lancer | 12 | 1.0 | 10 | 12 | 4% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| built | steppe-raider | 12 | 1.0 | 13 | 16 | 5% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | steppe-raider | 12 | 1.0 | 13 | 15 | 4% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| over | skiff-lancer | 12 | 1.0 | 14 | 17 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| tide | lamplighter | 12 | 1.0 | 0 | 0 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 76 | 0.0 |
| tide-go | skiff-lancer | 12 | 1.0 | 0 | 0 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| edge | turtle | 12 | 1.0 | 0 | 0 | 0% | 0.00 | 0.25 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | turtle | 1 | 0.9 | 62 | 72 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | riflemen | 1 | 0.9 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | longlight | 1 | 0.9 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.3 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | splinter | 1 | 0.8 | 8 | 9 | 8% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | kestrel | 12 | 0.8 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.4 |
| behind | colossus | 2 | 0.8 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | longlight | 2 | 0.8 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | riflemen | 12 | 0.7 | 41 | 45 | 1% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 5 | 0.0 |
| through | kestrel | 12 | 0.7 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.3 |
| tide | splinter | 12 | 0.7 | 0 | 0 | 0% | 0.00 | 0.17 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| edge | colossus | 2 | 0.6 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | turtle | 1 | 0.6 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | colossus | 2 | 0.6 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | riflemen | 12 | 0.5 | 29 | 35 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| beyond | longlight | 2 | 0.5 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.2 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge | riflemen | 12 | 0.5 | 26 | 29 | 3% | 0.00 | 0.08 | 0.1 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| changes | kestrel | 12 | 0.5 | 2 | 2 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.2 |
| behind | longlight | 1 | 0.4 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | shrike | 60 | 0.3 | 9 | 11 | 3% | 0.00 | 0.08 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| behind | riflemen | 1 | 0.3 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | colossus | 1 | 0.3 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | kestrel | 12 | 0.2 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.1 |
| built-on | longlight | 2 | 0.2 | 17 | 20 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | turtle | 1 | 0.2 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.1 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | shrike | 1 | 0.1 | 7 | 7 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | longlight | 1 | 0.1 | 41 | 39 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | longlight | 1 | 0.1 | 85 | 87 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | longlight | 2 | 0.1 | 85 | 87 | 0% | 0.00 | 0.00 | 0.1 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| hurry | skiff-lancer | 1 | 0.1 | 12 | 13 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| built | riflemen | 12 | 0.0 | 42 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| crowd | riflemen | 12 | 0.0 | 41 | 46 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| over | riflemen | 12 | 0.0 | 43 | 48 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 4 | 0.0 |
| over | steppe-raider | 12 | 0.0 | 13 | 16 | 4% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| start | halberd | 1 | 0.0 | 19 | 19 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | colossus | 1 | 0.0 | 37 | 37 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | gun-truck | 1 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | steppe-raider | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | skiff-lancer | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | turtle | 1 | 0.0 | 24 | 24 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | riflemen | 1 | 0.0 | 27 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | splinter | 1 | 0.0 | 10 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | lamplighter | 1 | 0.0 | 16 | 16 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | groundswell | 1 | 0.0 | 26 | 25 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| start | kestrel | 1 | 0.0 | 4 | 2 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | halberd | 1 | 0.0 | 25 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | colossus | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | colossus | 2 | 0.0 | 52 | 56 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | gun-truck | 1 | 0.0 | 18 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | steppe-raider | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | skiff-lancer | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | turtle | 1 | 0.0 | 32 | 32 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | riflemen | 1 | 0.0 | 40 | 40 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | splinter | 1 | 0.0 | 9 | 8 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | lamplighter | 1 | 0.0 | 14 | 14 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | groundswell | 1 | 0.0 | 21 | 21 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 1 | 0.0 | 9 | 9 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | shrike | 12 | 0.0 | 10 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| crowd | kestrel | 1 | 0.0 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | longlight | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| crowd | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| slope | colossus | 2 | 0.0 | 89 | 88 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 24 | 0.0 |
| over | halberd | 1 | 0.0 | 28 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | colossus | 1 | 0.0 | 50 | 49 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | colossus | 2 | 0.0 | 53 | 53 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 13 | 0.0 |
| over | gun-truck | 1 | 0.0 | 20 | 20 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | steppe-raider | 1 | 0.0 | 13 | 13 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | skiff-lancer | 1 | 0.0 | 13 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | turtle | 1 | 0.0 | 34 | 34 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | riflemen | 1 | 0.0 | 42 | 42 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | longlight | 1 | 0.0 | 47 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| over | longlight | 2 | 0.0 | 47 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 8 | 0.0 |
| bridge | longlight | 2 | 0.0 | 30 | 30 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| bridge-one | longlight | 2 | 0.0 | 32 | 32 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gate | colossus | 2 | 0.0 | 40 | 44 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gate | longlight | 2 | 0.0 | 30 | 29 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 9 | 0.0 |
| gap | halberd | 1 | 0.0 | 19 | 19 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | colossus | 1 | 0.0 | 35 | 34 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | colossus | 2 | 0.0 | 44 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| gap | gun-truck | 1 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | steppe-raider | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | skiff-lancer | 1 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | turtle | 1 | 0.0 | 24 | 23 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | riflemen | 1 | 0.0 | 29 | 29 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | splinter | 1 | 0.0 | 11 | 10 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | lamplighter | 1 | 0.0 | 18 | 18 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| gap | groundswell | 1 | 0.0 | 27 | 27 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| through | shrike | 12 | 0.0 | 9 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| through | longlight | 2 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| built | colossus | 2 | 0.0 | 52 | 53 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| built | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| harbour | splinter | 2 | 0.0 | 9 | 9 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| harbour | lamplighter | 2 | 0.0 | 14 | 14 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 1 | 0.0 |
| harbour | groundswell | 2 | 0.0 | 21 | 21 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 3 | 0.0 |
| tide | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 76 | 0.0 |
| tide | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 21 | 0.0 |
| tide | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 10 | 0.0 |
| tide | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | skiff-lancer | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 6 | 0.0 |
| tide | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 7 | 0.0 |
| tide-go | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 12 | 0.0 |
| tide-go | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| tide-go | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| ashore | skiff-lancer | 1 | 0.0 | 24 | 23 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| sortie | kestrel | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| sortie | kestrel | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | splinter | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | lamplighter | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | groundswell | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | shrike | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | longlight | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| edge | longlight | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | groundswell | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| beyond | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | halberd | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | colossus | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | colossus | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | gun-truck | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | gun-truck | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | steppe-raider | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | steppe-raider | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | skiff-lancer | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | turtle | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | riflemen | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | riflemen | 12 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | longlight | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| wall | longlight | 2 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| behind | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| flyer | kestrel | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | splinter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | lamplighter | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | groundswell | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| diver | shrike | 1 | 0.0 | 0 | 0 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | halberd | 1 | 0.0 | 25 | 26 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | colossus | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | colossus | 2 | 0.0 | 52 | 56 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | gun-truck | 1 | 0.0 | 18 | 19 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | steppe-raider | 1 | 0.0 | 12 | 12 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | turtle | 1 | 0.0 | 32 | 33 | 3% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | riflemen | 1 | 0.0 | 40 | 41 | 2% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | lamplighter | 1 | 0.0 | 14 | 14 | 4% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | groundswell | 1 | 0.0 | 21 | 22 | 5% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | shrike | 1 | 0.0 | 9 | 9 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | shrike | 12 | 0.0 | 10 | 10 | 1% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 2 | 0.0 |
| hurry | kestrel | 1 | 0.0 | 4 | 3 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | longlight | 1 | 0.0 | 46 | 46 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| hurry | longlight | 2 | 0.0 | 47 | 47 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
| changes | kestrel | 1 | 0.0 | 1 | 1 | 0% | 0.00 | 0.00 | 0.0 | 0.0 | 0.0 | 0 | 0 | 0 | 0.0 |
