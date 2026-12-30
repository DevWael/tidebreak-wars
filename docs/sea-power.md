# The sea decides

What was asked: [next/sea-power.md](next/sea-power.md). A player who was told to win at sea won with aircraft alone. This page says what we found, what changed, and what it does.

## For players

- **High water carries the guns.** While the sea is high, ships and Harpoon Piers reach a quarter further: a Lamplighter 87 m and not 70 m, a Groundswell 137 m and not 110 m. They fire over the shore into the middle of a base.
- **You can plan it.** Select ships: the inner line is what they reach now, the outer line of dots what they will reach at high water. Every enemy building within it has a ring, orange when they reach it already.
- **You see it happen.** When the sea is high, one line grows around all your warships, as far as they reach from now on, and fades.
- **You can see it coming.** Point at an enemy ship: the same lines show what of your base it reaches.
- **What stops a fleet:** a Harpoon Pier (it gains the same at high water), submarines and small boats, bombers, and a Siege Mortar, which outranges every ship. And the clock: when the sea leaves, the reach goes back, and a ship on the flats lies still until the water comes.

## What we found

Computers on Hard, one against one, 8 matches each, up to 45 minutes. SEAROWS

**Before**

BEFORE

- On the coasts for eight, ships are a sixth to a quarter of the army, and only about one in eight ever hits a building. A fleet decided 1 of the matches that ended.
- **High water changed nothing for a gun.** A base lies 110 to 125 m from the nearest water at low and at high water (`SpeedTest -- shores`). The moment the game is named after did not exist for ships there.
- Nine of ten ships are sunk by ships. The fleets cancel each other out.
- **The yard** is there after 7 to 13 minutes on Hard, in every match on the large coasts and in about two of three on the small ones. It falls to aircraft and ships, hardly ever to anything on land.
- **The fleet of the computer was sent out and called home every four seconds while the sea fell,** for two minutes and more. It stood still and ran aground. Test: `SeaPowerTests`.
- **It sent ships one by one** on a voyage of 1.4 km, because it knew of no danger at the goal.

## What was changed

| What | Where | Why |
| --- | --- | --- |
| Whatever floats reaches 25% further at high water | `World.SeaPower.cs` | One number, for everybody, at a moment that the clock and the voice announce already |
| A fleet that would come up to four minutes before high water waits and comes with it | `Builder.Fleet.cs`, `WaitsForHighWater` | A computer that knows the moment is one that a player has to fear at the moment |
| A ship over ground that falls dry goes to the next deep water, and sails on from there | the same, `IsLate` | It no longer turns round again and again |
| For more than 500 m the fleet gathers three or four ships first, for three minutes at most | the same, `Squadron` | One after the other they only fell one after the other |

Decided:

- **At high water and not by the height of the water.** A range that grows each second is a number nobody can plan with.
- **Piers too,** so that the answer on the shore does not become useless at the very moment it is needed.
- **Ships do not get stronger,** neither tougher nor cheaper: no price and no table changed.
- **A ship on the flats** stays as it was: it shoots and does not move. Ships lie aground for about a tenth of the time on the large coasts, and 2 to 4% of what is lost at sea is lost there.
- **With a sea that stands still** at high water the longer reach is always there, at low water never.

## For builders

- `world.IsHighWater`, `world.RangeOf(i)` (what a unit reaches now, with it), `world.RangeAtHighWater(player, type)`. Never compute it from `UnitType.Range`.
- `game/Battle.SeaPower.cs` draws the lines, for 16 ships at most.
- **Matches with ships are not the ones of before,** so old replays with ships end differently. The expected fingerprint of the crowd is the same: it has no high water with ships in reach.
- **Measure:** `SpeedTest -- seapower 8 Hard maps="Storm Coast" seas=Slow [kinds] [lift=none|half|tide|fleet]`. `half`, `tide` and `fleet` take one of the rules away from one side of each match.
- **Find a landing for a picture:** `SpeedTest -- seapower 12 Hard moments maps="Wadden Sea" seas=Slow`, then `tools/look.sh` with the words it prints and `--teams=1v1`.
