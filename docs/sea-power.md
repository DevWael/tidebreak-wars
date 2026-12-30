# The sea decides

What was asked: [next/sea-power.md](next/sea-power.md). A player who was told to win at sea won with aircraft alone. This page says what we found, what changed, and what it does.

## For players

- **High water carries the guns.** While the sea is high, ships and Harpoon Piers reach a quarter further: a Lamplighter 87 m and not 70 m, a Groundswell 137 m and not 110 m. They fire over the shore into the middle of a base.
- **You can plan it.** Select ships: the inner line is what they reach now, the outer line of dots what they will reach at high water. Every enemy building that they can hit from there has a ring, orange when they reach it already.
- **You see it happen.** When the sea is high, one line grows around all your warships, as far as they reach from now on, and fades.
- **You can see it coming.** Point at an enemy ship: the same lines show what of your base it reaches.
- **What stops a fleet:** a Harpoon Pier (it gains the same at high water), submarines and small boats, bombers, and a Siege Mortar, which outranges every ship. And the clock: when the sea leaves, the reach goes back, and a ship on the flats lies still until the water comes.

![Five Lamplighters at high water: the line around all of them, and what they hit](../design/shots/sea-power-reach.jpg)

Played by hand on Wadden Sea against Easy: five ships at the end of high water. The line lies around the whole base.

![Ships fire over the shore at high water](../design/shots/sea-power-landing.jpg)

From a real match between two computers on Hard (Wadden Sea, slow sea, match 8, 24:26): ships and a Sky Carrier in front of the base at high water, and drones over it.

## What we found

Two computers on Hard, one against one, at most 45 minutes.

- On the coasts for eight, ships are a sixth to a quarter of the army, and only one in eight ever hit a building. Of 48 matches with an end on Storm Coast and Salt Coast a fleet decided one. (It decides when ships did half of the harm to the buildings that make something.)
- **High water changed nothing for a gun.** There most bases lie 110 to 130 m from the nearest water, at low and at high water alike (`SpeedTest -- shores`). The moment the game is named after did not exist for ships.
- **Ships are stopped by ships:** seven to nine of ten on the large coasts. On the small ones aircraft, land and ships share it. The Harpoon Pier sinks hardly anything.
- **The yard** is there after 7 to 10 minutes on the large coasts, and after 9 to 14 on the small ones, there in about two of three matches. Of 99 yards that fell, 41 fell to ships, 38 to aircraft and 20 to land units. Ships destroy about their own price, so a yard is worth it, but no more than a factory.
- **By hand against Medium:** whoever builds the yard first is attacked on foot at 4:40, still at low water, and loses his power plants. Going to sea begins after the first defence.
- **The fleet of the computer was sent out and called home every four seconds while the sea fell,** for two minutes and more. It stood still and ran aground. Test: `SeaPowerTests`.
- **It sent ships one by one** on a voyage of 1.4 km, because it knew of no danger at the goal.

## What was changed

| What | Where | Why |
| --- | --- | --- |
| Whatever floats reaches 25% further at high water | `World.SeaPower.cs` | One number, for everybody, at a moment that the clock and the voice announce already |
| A fleet that would come up to four minutes before high water waits and comes with it | `Builder.Fleet.cs`, `WaitsForHighWater` | A computer that knows the moment is one that a player has to fear at the moment |
| It chooses its goal by what it will reach then | the same, `_comes` | Else it would never see what only high water opens |
| A ship over ground that falls dry goes to the next deep water, and sails on from there | the same, `IsLate` | It no longer turns round again and again |
| For more than 500 m the fleet gathers three or four ships first, for three minutes at most | the same, `Squadron` | One after the other they only fell one after the other |

Decided:

- **At high water and not by the height of the water.** A range that grows each second is a number nobody can plan with.
- **Piers too,** so that the answer on the shore does not become useless at the very moment it is needed.
- **Ships do not get stronger,** neither tougher nor cheaper: no price and no table changed.
- **A ship on the flats** stays as it was: it shoots and does not move. Ships lie aground for about a tenth of the time on the large coasts, and 2 to 4% of what is lost at sea is lost there.
- **With a sea that stands still** at high water the longer reach is always there, at low water never.

## Measured

**One side with all of it, one side as before,** on Hard and in a slow sea: the side with it won 10 of 12 on Storm Coast, 11 of 14 on Salt Coast and 8 of 12 on Northern Fjords, **29 of 38** together. 22 of the 60 matches had no end.

**Both sides before, both sides after,** 8 matches on each of the five coasts (Storm Coast, Salt Coast, Northern Fjords, Strait of Malacca, Wadden Sea):

| Sea | A fleet decided, before | After |
| --- | --- | --- |
| Normal and slow | 3 of 56 with an end | 2 of 48 |
| Stands at high water | 10 of 38 | 16 of 35 |

- **Between two equal computers the sea still does not decide while it comes and goes.** Both fleets are better now, and they stop each other. It decides more often only where high water stays.
- **Fewer matches end on the large coasts:** 38 of 72 within 45 minutes, before 47. That can be chance, and the state after also has the work of other threads in it.
- **The time of a tick** with eight computers on Salt Coast, 14 minutes, two matches each: 1.07 and 0.99 ms, before 1.05 and 1.07.
- **The countries:** on Hard, the way of [countries.md](countries.md), 600 matches on the three small coasts, 120 for each country. One number can be about 5 points off.

| | United States | France | Germany | Pakistan | Ukraine | Russia | China | Egypt | North Korea | Iran |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Before | 43% | 54% | 37% | 64% | 51% | 62% | 49% | 55% | 45% | 40% |
| After | 45% | 52% | 36% | 62% | 55% | 63% | 49% | 58% | 39% | 42% |

  Nothing moved by more than chance. But Germany, Pakistan and Russia were outside 40 to 60 already in this count, and North Korea is now at 39%: that is for the thread balance.

## Not done, not proven

- Of three matches by hand only parts of two were played: Medium until minute 5, Easy until minute 15. Hard was not played.
- The cost of drawing the lines is limited (900 strokes for each line) and not measured.
- Not counted: very slow and low water after the change, the countries on the large coasts, teams, Medium and Admiral.
- That a player understands the lines without help has only been judged from pictures.

## For builders

- `world.IsHighWater`, `world.RangeOf(i)` (what a unit reaches now, with it), `world.RangeAtHighWater(player, type)`. Never compute it from `UnitType.Range`.
- `game/Battle.SeaPower.cs` draws the lines, for 16 ships at most.
- **Matches with ships are not the ones of before,** so old replays with ships end differently. The expected fingerprint of the crowd is the same: it has no high water with ships in reach.
- **Measure:** `SpeedTest -- seapower 8 Hard maps="Storm Coast" seas=Slow [kinds] [lift=none|half|tide|fleet|all]`. `half`, `tide` and `fleet` take one of the rules away from one side of each match, `all` takes all of them, `none` from both.
- **Find a landing for a picture:** `SpeedTest -- seapower 12 Hard moments maps="Wadden Sea" seas=Slow`, then `tools/look.sh` with the words it prints and `--teams=1v1`.
