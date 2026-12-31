# The great moments

A match has moments that one shows to a friend. They were made one after the other; here they are looked at as one row, always from the usual height, in the middle of a real match between two computers (`tools/great.sh`). What was asked: [next/great-moments.md](next/great-moments.md).

@@NOW@@
## How each of them is built now

A **breath** before, a **blow**, and what **stays**.

| | Breath | Blow | Stays |
| --- | --- | --- | --- |
| The sea | Rollers run in over the flats as long as it rises. In the last 13 s one great wave comes out of the deep | It breaks on every shore at once, in the second in which the sea is full | White water that thins out for half a minute |
| All big weapons | In the last 1.7 s it gets darker and quieter around the place. Only before the first hit, so nothing flickers | Light on ground and units, a push through water, grass and smoke, one jolt | Earth burnt black in rays that glows at first, for the rest of the match, and fires for half a minute |
| Nuclear missile | | As before | The black star. The fallout is a green ring with thin swathes, and no longer paints the burnt earth green |
| Tsar Bomb | | A wall of fire runs outwards in five rings | A larger star, with fire at its edge |
| Submarine | | Blue-white light and white clouds, one place after the other: no small copy of the nuclear missile | Three stars |
| Thunder Gun | A needle of blue light stands where the shot will come down | A ball of fire and glowing rocks | A burnt track along the way that the player led it |
| Hammer, Sunflower | The day gets darker beside their light | | Burnt ground, and fires along the line |
| Monsoon | Dusk under black clouds | Each bolt lights up its place and throws up earth or water | The stars of the bolts for 80 s, fires |
| Dragon Rain | The rockets are in the sky for 3 s before they hit, each on its line of smoke | Larger bursts | Black holes that glow, fires |
| High Dam | | The crest stands half as high again as the water behind it (which is what the rules count) | Brown mud with puddles for a minute and a half |
| Ash Storm | | Something bursts in its heart every two seconds | Fires in the ash |
| Thousand Wings | A dark flock, each with a red light that beats | Those that dive draw a line of smoke | Black spots and fires |
| A giant wakes | Steam bursts out of the dock four times, then it stands up and the ground jumps | With its first look: a wave of light (Longlight), an eruption (Domna) | Torn earth around the dock |
| A giant falls | It leans over, and it gets darker | Fire along all of it, and a bank of dust that rolls over everything around it | Black earth, glowing pieces, fires |
| A main building falls | It burns out from inside, one floor after the other, for a second and a half | All of it goes up at once | A black star, a column of smoke, fires |
| An airship falls | The gas burns from one end to the other, and flames stand along it as it sinks | It strikes with all of its length, the nose first | Its burning frame for more than a minute |
| Wall of sand, whirlwind | As before | As before | Drifts of sand; a torn, wet track or a line of foam, and planks that fall out of it |

The ghost ship, the volcano and the victory were left as they were.

- `game/Battle.Great.cs`: the sea, main buildings, airships, giants, the tracks of storms, and the darkness before a blow.
- `game/StrikeMarks.cs` and `strike_mark.gdshader`: what stays on the ground. At most 40 burnt stars in a match; then the oldest goes. The sea washes them away as high as it comes. They are in a save, and who comes back to a match with friends gets them too.
- What belongs to one weapon is in its own file: see `game/StrikeLook.cs`.
- The rules know nothing of all this. No damage, time or radius is different, there is no new text and no new sound: the last wave uses the sound of the High Dam, a main building that of a giant that falls, an airship that of a ship from which a part breaks off.
- Who has turned off **Bright flashes** gets a fifth of the darkness and of the light, as before.
- `tools/great.sh FOLDER [NAMES]` takes the ten pictures of each moment, `tools/great_sheet.py` puts two such folders on one sheet.

## The first look

![Six of the ten pictures of each moment, before](../design/shots/great-first.jpg)

Marks from 1 to 10: do I see it coming, is it large, do I feel the weight, what stays behind, is it unlike the others.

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
