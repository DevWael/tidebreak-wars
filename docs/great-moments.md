# The great moments

A match has moments that one shows to a friend. They were made one after the other; here they are looked at as one row, always from the usual height, in the middle of a real match between two computers (`tools/great.sh`). What was asked: [next/great-moments.md](next/great-moments.md).

## The third round

What was asked: [next/great-third.md](next/great-third.md). Before above, now below: the tide and the Longlight, then a main building and the Hammer at night.

![The tide and the Longlight, before and now](long-run/great-third-1.jpg)
![A main building and the Hammer from Orbit at night, before and now](long-run/great-third-2.jpg)

### What a player sees now

- **The tide.** 24 seconds before it is full the sea draws back and the flats lie bare and wet. Then a crescent of white water comes out of the deep and falls down in the second in which the sea is full.
- **The world feels a great blow.** A front runs out from it with dust: soldiers duck, vehicles rock, ships roll, birds fly up, corn catches fire, villages lose their light for a while, ash comes down, and the largest tear the clouds open.
- **Giants.** Domna throws a tree of fire and slag when it wakes, and the ground around it breaks; the Longlight sends its lightning to earth and turns its light once around. Both leave footprints, let off steam with each step, and below half health bleed slag or lightning. One furnace bursts when it falls, one lamp breaks.
- **Weapons.** Hammer: threads of light before, pillars of fire, rods that stand for a while, a furrow that glows. Thunder Gun: lightning crawls away over the ground and goes on glowing. Thousand Wings: drones one can see, each with a flame behind it. Sunflower: flames beside its way and a glowing cut. Ash Storm: its own lightning. Monsoon: a first great bolt.
- **A main building** goes up as a tower of fire, and a black column stands over the base for more than a minute.
- **Bad weather** comes with a face: a dark roll of cloud with wind in front of it. Its lightning goes down somewhere in the view, never beside a unit.

### What the judges said

Two fresh judges, one after the other. Neither knew which row was the old one; the order was random. Six still pictures for each row, five marks, sum of 50. After the first one the faults that it named were worked on; the second one saw the result.

| Moment | First judge | Second judge |
| --- | --- | --- |
| The sea comes over the land | 19 → 33 | 18 → 35 |
| A main building falls | 19 → 30 | 21 → 28 |
| Longlight wakes | 25 → 32 | 27 → 33 |
| Thunder Gun | 30 → 36 | 31 → 35 |
| Hammer from Orbit | 37 → 38 | 32 → 37 |
| Hammer, at night | 37 → 39 | 33 → 40 |
| Thousand Wings | 30 → 32 | 26 → 31 |
| Thousand Wings, at night | 28 → 30 | 26 → 33 |
| Domna falls | 27 → 28 | 23 → 28 |
| Longlight falls | 27 → 29 | 29 → 32 |
| An airship falls | 23 → 26 | 22 → 26 |
| Domna wakes | 26 → 31 | **29 → 27** |
| Domna wakes, at night | 28 → 33 | **33 → 29** |
| Dragon Rain | **37 → 30** | 35 → 37 |
| Ash Storm | 37 → 39 | 35 → 35 |
| Monsoon | 32 → 34 | 34 → 34 |
| Sunflower | 33 → 34 | 36 → 37 |
| Tsar Bomb | 41 → 39 | 40 → 39 |
| Nuclear missile | 35 → 34 | 33 → 34 |
| Missiles of the submarine | 30 → 29 | 27 → 27 |
| Volcano | 38 → 38 | not shown |

**The aim was 38 or more for each and more than 42 for the best. It is not reached**: by the second judge only the Hammer at night and the Tsar Bomb have 38 or more, and none has 42. The two judges do not agree about Domna: the second found its cracks "louder, but less believable". They are broken up and less bright since, and nobody but the maker has looked at that.

### Decisions

- **The sea is drawn lower than the rules have it** while it draws back, by up to 1.7 m. It follows from the tick alone (`Battle.SeaAt`), so ships, docks, saves and replays agree about it. For the rules the flats are under water all that time: nobody can drive there.
- **Cracks belong to the giants.** For one day they were under bombs, rockets, storms and airships too. The first judge said that they made all moments alike and spoiled the Dragon Rain, so they are gone there, and the bombs and the submarine look as before.
- **The High Dam looks as before.** More spray only hid the units in it. The land around feels it now.
- **"No more layers than now" is read as the worst moment of the whole game.** That is the Monsoon, and it has become cheaper; some small moments have become a little dearer.
- The test of the nuclear missile has another seed, because with the old one the missile is shot down in both versions. That of the High Dam has another map, because on the old one the opponent has lost before.

### Measured

- The parts powers, giants, saves, breaking, sea, weather, night, replays, land, nature, wild and life pass. `tools/check.py` has 0 problems. The full test was not run.
- `tools/shaders.sh`: no shader comes late, on the preset Highest and on Low.
- **Layers** (`tools/great_costs.py`), the worst picture of each moment, before → now. "Before" is the state this round began from, so the work of others since then is in the numbers too:

| Moment | Layers | Moment | Layers |
|---|---|---|---|
| Monsoon | 9.40 → 5.38 | Thunder Gun | 4.14 → 4.91 |
| Ash Storm | 5.03 → 5.16 | Dragon Rain | 2.89 → 3.22 |
| Longlight wakes | 2.84 → 3.11 | Airship falls | 1.89 → 2.32 |
| Domna wakes | 2.69 → 2.26 | Sunflower | 2.07 → 2.21 |
| Hammer | 1.71 → 1.92 | Thousand Wings | 1.39 → 1.72 |
| The great tide | 1.31 → 1.67 | A main building | 0.75 → 1.47 |

- **Long pictures** (`--cost=1`, six moments, before and now by turns). Both versions have single pictures of 10 to 110 ms that come at another time in each run, on a machine that did other work too. When a strike begins, .NET translates its code for the first time: 14 to 32 ms, before as now. A picture of 79 to 157 ms came about a second after the start of the test, in most runs of the Thousand Wings now and in none before; where it was measured, 75 to 82 ms of it were .NET tidying its memory. So the limit of 10 ms for each picture is not proven, neither before nor now.

### Not reached, not proven

- The aim of the judges, see above. Weakest now: the airship, Domna, the missiles of the submarine, a main building.
- No hatches that open, no crews on deck, no pieces that hang from a hurt giant. Pieces still fall off, as before.
- The ghost ship, the wall of sand, the whirlwind and the victory were not photographed again.
- The lightning of the weather and the lightning of a hurt Longlight are built, but no picture has caught them clearly.
- Nobody has looked at the pictures of the preset Low; only its shaders were checked.
- No graphics card has drawn any of this: all times and pictures come from a computer without one.

### Where it is

`Battle.Felt.cs` (what the world feels), `Battle.Wakers.cs` (giants), `Battle.Storms.cs` (the face of the weather), `TideWall.cs` (the great wave), `Effects.Great.cs`, new kinds of marks in `StrikeMarks.cs`. `tools/great_costs.py` counts the layers of a moment before and now. For tests: `--hurt=25` in `tools/great.txt` options shows a giant that is nearly lost, `--weather=Rain:60 --goes=20` lets rain begin after 20 seconds.

## Before and now

![Six of the ten pictures of each moment, before above and now below](../design/shots/great-now.jpg)

A fresh judge, who knew neither the plan nor the marks below, looked once at both rows. Five marks each, in this order: do I see it coming, is it large, do I feel the weight, what stays behind, is it unlike the others.

| Moment | Before | Now | Sum |
| --- | --- | --- | --- |
| The sea comes over the land | 5 5 2 3 6 | 6 6 5 3 7 | 21 → 27 |
| Nuclear missile | 8 7 7 6 6 | 8 8 7 7 6 | 34 → 36 |
| Tsar Bomb | 8 8 7 5 6 | 8 9 8 8 7 | 34 → 40 |
| Hammer from Orbit | 7 5 5 6 7 | 7 5 6 6 7 | 30 → 31 |
| Missiles of the submarine | 8 7 6 5 6 | 8 7 6 6 7 | 32 → 34 |
| Thunder Gun | 5 4 4 4 6 | 5 4 5 5 6 | 23 → 25 |
| Sunflower | 8 7 5 5 8 | 8 7 6 4 8 | 33 → 33 |
| Monsoon | 7 7 4 5 8 | 7 7 4 5 8 | 31 → 31 |
| Dragon Rain | 7 6 6 7 6 | 8 7 7 7 7 | 32 → 36 |
| High Dam | 8 6 5 4 8 | 8 6 6 8 8 | 31 → 36 |
| Ash Storm | 8 7 5 5 7 | 8 8 6 6 7 | 32 → 35 |
| Thousand Wings | 5 4 5 6 6 | 6 5 5 6 7 | 26 → 29 |
| Longlight wakes | 3 4 3 3 7 | 4 6 6 4 7 | 20 → 27 |
| Domna wakes | 3 4 2 2 6 | 4 5 5 3 6 | 17 → 23 |
| Longlight falls | 6 6 5 5 6 | 6 7 7 6 7 | 28 → 33 |
| Domna falls | 6 5 5 5 5 | 6 6 6 7 6 | 26 → 31 |
| A main building falls | 3 3 3 5 4 | 3 7 6 6 5 | 18 → 27 |
| An airship falls | 4 5 4 1 5 | 5 7 7 6 7 | 19 → 32 |
| Ghost ship | 7 6 4 5 8 | 7 6 4 5 8 | 30 → 30 |
| Wall of sand | 8 9 6 3 9 | 8 9 6 3 9 | 35 → 35 |
| Whirlwind | 8 8 6 2 9 | 8 8 7 6 9 | 33 → 38 |
| Volcano | 7 8 7 8 9 | 7 8 7 8 9 | 39 → 39 |
| Victory | 4 6 6 5 9 | 4 6 6 5 9 | 30 → 30 |

**The aim was that none is below 8, and by this judge it is not reached**: 88 of 115 marks are below it. All together rose from 5.7 to 6.4. The judge saw still pictures: no movement, no shaking, no sound.

### The second round

For version 0.28 the five weakest were made anew, and the same judge looked once more. This time there was also a short row of pictures close in time, for the movement.

| Moment | Before | Now | Sum |
| --- | --- | --- | --- |
| The sea comes over the land | 5 5 2 3 6 | 7 7 6 5 7 | 21 → 32 |
| Thunder Gun | 5 4 4 5 6 | 6 5 6 6 7 | 24 → 30 |
| Monsoon | 7 6 4 5 8 | 8 8 6 6 8 | 30 → 36 |
| Longlight wakes | 3 4 3 2 7 | 5 8 7 5 8 | 19 → 33 |
| Domna wakes | 3 4 2 2 6 | 5 7 7 7 7 | 17 → 33 |

The judge then named four faults. They were worked on, and only the maker has looked since: the foam of the great wave lay on the beach like a white sheet (now an edge of foam runs in, with thin water behind it), the clouds of the Monsoon hid the base (now they are thin wherever they stand in front of it), the light of the Longlight hid the Longlight (now half as strong), and balls of fire are flat and orange (now with folds, but only a little better).

After the first marks one more round had taken up what the judge had named: the last wave of the sea throws water and driftwood on land and leaves a wet edge; a main building burns before it goes, and the blow comes sooner; a dock steams before its giant wakes, and the earth around it is torn wider; the Sunflower leaves a burnt track; the Monsoon leaves puddles; the fire of the Tsar Bomb is a wall and no string of lamps; the smoke of the submarine is gone sooner; the flash no longer covers a giant that falls; glowing ground cools to cracks and no longer to flat red patches. The sheet above shows the state of today.

## How each of them is built now

A **breath** before, a **blow**, and what **stays**.

| | Breath | Blow | Stays |
| --- | --- | --- | --- |
| The sea | Rollers run in over the flats as long as it rises. In the last 13 s one great wave comes out of the deep | It breaks on every shore at once, in the second in which the sea is full | It runs up the shore as an edge of foam, falls back, and comes twice more, each time less. For a minute the shore is dark and wet, with a line of weed and wood |
| All big weapons | In the last 1.7 s it gets darker and quieter around the place. Only before the first hit, so nothing flickers | Light on ground and units, a push through water, grass and smoke, one jolt | Earth burnt black in rays that glows at first, for the rest of the match, and fires for half a minute |
| Nuclear missile | | As before | The black star. The fallout is a green ring with thin swathes, and no longer paints the burnt earth green |
| Tsar Bomb | | A wall of fire runs outwards in five rings | A larger star, with fire at its edge |
| Submarine | | Blue-white light and white clouds, one place after the other: no small copy of the nuclear missile | Three stars |
| Thunder Gun | A thin blue line aims for 5 s and gets brighter | A flash, a ring, a fountain of earth, and a crater that glows | A burnt track along the way that the player led it |
| Hammer, Sunflower | The day gets darker beside their light | | Burnt ground, and fires along the line |
| Monsoon | Dusk under black clouds with an open middle | Heavy rain; each bolt lights up its place and the cloud, and throws up earth or water | The stars of the bolts for 80 s, puddles, fires |
| Dragon Rain | The rockets are in the sky for 3 s before they hit, each on its line of smoke | Larger bursts | Black holes that glow, fires |
| High Dam | | The crest stands half as high again as the water behind it (which is what the rules count) | Brown mud with puddles for a minute and a half |
| Ash Storm | | Something bursts in its heart every two seconds | Fires in the ash |
| Thousand Wings | A dark flock, each with a red light that beats | Those that dive draw a line of smoke | Black spots and fires |
| A giant wakes | The ground cracks (around the Domna it glows), and steam bursts out of the dock four times, with jets of water or of fire. Then it stands up, earth flies and the ground jumps | With its first look: a wave of light (Longlight), an eruption (Domna) | Torn earth around the dock |
| A giant falls | It leans over, and it gets darker | Fire along all of it, and a bank of dust that rolls over everything around it | Black earth, glowing pieces, fires |
| A main building falls | It burns out from inside, one floor after the other, for a second and a half | All of it goes up at once | A black star, a column of smoke, fires |
| An airship falls | The gas burns from one end to the other, and flames stand along it as it sinks | It strikes with all of its length, the nose first | Its burning frame for more than a minute |
| Wall of sand, whirlwind | As before | As before | Drifts of sand; a torn, wet track or a line of foam, and planks that fall out of it |

The ghost ship, the volcano and the victory were left as they were.

- `game/Battle.Great.cs`: the sea, main buildings, airships, giants, the tracks of storms, and the darkness before a blow.
- `game/StrikeMarks.cs` and `strike_mark.gdshader`: what stays on the ground. At most 40 burnt stars in a match; then the oldest goes. The sea washes them away as high as it comes. They are in a save, and who comes back to a match with friends gets them too.
- What belongs to one weapon is in its own file: see `game/StrikeLook.cs`.
- The rules know nothing of all this. No damage, time or radius is different, there is no new text and no new sound file: the last wave uses the sound of the High Dam, a main building that of a giant that falls, an airship that of a ship from which a part breaks off.
- **Jumps in a replay:** `game/BurntList.cs` writes down what burns while the timeline is made, so the burnt ground is there also when nobody saw the blow. An airship that falls is not in it.
- **Ready before it falls:** what the first blast of a match needs is made behind the loading picture and while the missile flies, one piece for each picture.
- Who has turned off **Bright flashes** gets a fifth of the darkness and of the light, as before.
- `tools/great.sh FOLDER [NAMES]` takes the ten pictures of each moment, with `--cost=1` the work for each picture and with `--hear=1` how loud it is (see `game/GreatRow.cs`), `tools/great_sheet.py` puts two such folders on one sheet.

## How it sounds

Measured in the running game, in LUFS. The number is how loud it is; less far below 0 is louder. Nobody has listened to it with ears.

| | 14 to 3 s before | Breath | Blow | Loudest of its minute |
| --- | --- | --- | --- | --- |
| Nuclear missile | -17.4 | -23.5 | -14.3 | the blow |
| Tsar Bomb | -18.1 | -22.7 | -14.1 | the blow |
| Hammer from Orbit | -17.3 | -24.2 | -13.2 | the blow |
| Monsoon | -17.1 | -22.0 | -13.7 | the blow |
| Thunder Gun | -17.0 | -24.6 | -16.3 | its later shots, -14.2 |
| High Dam | -18.3 | -25.5 | -20.0 | its wave when it arrives, -13.8 |
| A main building falls | -18.6 | -19.2 | -14.9 | the blow |
| The sea | -19.3 | -17.0 | -19.9 | the siren that warns of it, -15.1 |

- Nothing clips: no sample is over 0 dB before the last limiter, and the highest peak is -0.7 dB.
- Before this round no weapon was the loudest thing of its own minute; a voice always was. Blows now have a channel of their own (`Sounds.Blows`), as loud as the effects are set, and everything else makes room for them for a moment.
- In the breath the battle and the alarm are up to 11 dB quieter. A main building and the sea have no such breath.

## How long it takes

Work for one picture at most, measured without drawing: nuclear missile 6.3 ms (30 before), High Dam 8.5 (10.8), Tsar Bomb 6.1, submarine 4.7, Hammer 4.6, Sunflower 6.5, Thunder Gun 7.8, Monsoon 6.4, the sea 7.9, Longlight 2.8, Domna 5.1. The aim was 10. How it runs on a real graphics card was not measured.

## Not reached, not proven

- None below 8: see the marks above.
- What the judge still misses: the wave of the sea has no height, the Thunder Gun is small, one cannot see single feet of a giant come down, and before it wakes there is no sign that lasts longer than a few seconds.
- The Ghost ship, the Volcano, the Wall of sand and the Victory were not touched in the second round.
- Nobody has heard it: there are only the numbers.

## The first look

![Six of the ten pictures of each moment, before](../design/shots/great-first.jpg)

The marks of the maker, from 1 to 10: do I see it coming, is it large, do I feel the weight, what stays behind, is it unlike the others.

| Moment | Coming | Large | Weight | Stays | Unlike | What is weak |
| --- | --- | --- | --- | --- | --- | --- |
| The sea comes over the land | 3 | 5 | 2 | 3 | 6 | The water only turns from brown to blue. No front, no surf, no blow |
| Nuclear missile | 6 | 9 | 8 | 4 | 7 | Seconds later the grass is green between the ruins |
| Tsar Bomb | 7 | 9 | 8 | 4 | 6 | The same |
| Hammer from Orbit | 8 | 7 | 7 | 6 | 9 | The ground around the holes is untouched |
| Missiles of the submarine | 6 | 7 | 7 | 4 | 5 | A small copy of the nuclear one, and nothing stays |
| Thunder Gun | 6 | 5 | 6 | 6 | 7 | Each shot is small beside its line |
| Sunflower | 9 | 7 | 7 | 6 | 9 | The land around the beam does not feel it |
| Monsoon | 7 | 6 | 5 | 5 | 7 | Sunshine under a thunderstorm |
| Dragon Rain | 5 | 7 | 6 | 6 | 6 | Nothing in the sky before the first rocket hits |
| High Dam | 8 | 6 | 6 | 5 | 9 | A strip of foam, not a wall. Dry a moment later |
| Ash Storm | 8 | 8 | 6 | 8 | 8 | |
| Thousand Wings | 6 | 5 | 5 | 6 | 7 | One hardly sees the swarm |
| Longlight wakes | 4 | 6 | 3 | 3 | 7 | It stands up, and nothing around it moves |
| Domna wakes | 4 | 6 | 3 | 3 | 7 | The same |
| Longlight falls | 8 | 6 | 6 | 6 | 7 | Two balls of fire. The land does not feel 60 m of steel |
| Domna falls | 8 | 6 | 6 | 6 | 7 | The same |
| A main building falls | 5 | 5 | 5 | 5 | 5 | Like any other building |
| An airship falls on a base | 5 | 4 | 5 | 2 | 6 | One bang, and it is as if nothing had been |
| Ghost ship | 8 | 8 | 8 | 9 | 10 | |
| Wall of sand | 9 | 10 | 8 | 7 | 10 | |
| Whirlwind | 9 | 8 | 8 | 7 | 10 | |
| Volcano | 8 | 9 | 8 | 10 | 10 | |
| Victory | 8 | 9 | 8 | 8 | 10 | |
