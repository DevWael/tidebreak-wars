# The largest moments

Both giants, the walking island and the eleven big weapons, one after the other. What was asked: [next/giants-two.md](next/giants-two.md). The marks of each are in [long-run/pieces.md](long-run/pieces.md).

Everything here is only for the eye. No rule and no number is changed, so matches, replays and saves are the same as before.

## What a player notices

- **Domna throws.** It was a small spark. Now a mass of slag as large as a tank leaves the ladle, pulls a glowing rope behind it, drips, throws a crown where it lands and leaves a pool that stays hot. In the sea it ends in steam. At night it lights the ground below its way.
- **Giants are heavy.** Each step throws earth, sends a shudder through the ground and shakes dust and rust out of the joints. Feet leave broken prints with toes. In the sea each step throws a crown of water, and it runs off the legs for a while on land.
- **One feels a giant before one sees it.** When one walks near the view but not in it, dust jumps off the ground and everything small shakes with each step. The ground also beats under its dock before it wakes, faster and faster.
- **A fallen giant burns.** A black column stands over the furnace for a minute and a half, thin white smoke over the lighthouse.
- **Each weapon has its own sign.** It lies white in the red area on the ground and on the small map, and a white ring closes on it: when it is shut, the blow falls. For weapons that go along a line a light runs along it. Nothing has to be read.
- **Each weapon leaves something else.** See the next table.
- **Smoke stays.** Lasting smoke and fire were painted over by the next explosions. They have a place of their own now.
- **The walking island tells where to shoot.** In its panel the one part that counts now is large, gold and beats; the others step back.

| Weapon | Its sign | One knows it by | What stays |
| --- | --- | --- | --- |
| Missile Silo | Atom | One missile, a white flash, a mushroom | One tall grey column and fires |
| Orbital Uplink | Hammer | Rods of light from above along a line | A glowing furrow, rods that stand in it |
| Submarine Pen | Three missiles out of a boat | Three blows, one after the other | A short glow, then pale ash and white steam |
| Thunder Gun | Lightning | One shell after the other, lightning over the ground | Blue glowing cracks |
| Sunflower Array | Flower | A beam that wanders | A cut through the base, yellow smoke |
| Monsoon Tower | Cloud | Dark clouds, rain, lightning | Puddles and wet ground |
| Bomber Base | Bomb | One bomber, the largest ball of fire | A black column over five fires |
| Dragon Battery | Rockets | Rockets from one side, for ten seconds | Red smoke, burnt-out cases in the ground |
| High Dam Sluice | Wave | A wall of water over the land | Mud, wide puddles, drift wood |
| Ash Mast | Volcano | A dark roll that wanders | Everything grey |
| Drone Hive | Wings | A flock that circles and dives | Drones on their noses, small fires |

## The weakest thing of each

| | Still the weakest |
| --- | --- |
| Domna | Its drops burn as many small separate flames |
| Longlight | It walks so calmly that its weight is felt less than that of Domna |
| Walking island | Its guns look alike from above |
| Missile Silo | The missile is small until it is quite near |
| Orbital Uplink | The rods that stand in the furrow are seen only from near |
| Submarine Pen | Three equal blows, the smallest balls of fire of all |
| Thunder Gun | Its dust hides the base between two shells |
| Sunflower Array | The cut is narrow among ruins |
| Monsoon Tower | The rain is the same everywhere; its puddles are faint |
| Bomber Base | The bomber itself is rarely in the view |
| Dragon Battery | The cases in the ground are seen only from near |
| High Dam Sluice | The edge of its mud is too straight on one side |
| Ash Mast | Inside the roll one sees nothing of what it breaks |
| Drone Hive | Its blows are small; the drones on their noses are seen only from near |

Sound is not marked: nobody has listened to it.

## When do they come?

Measured with the usual match and a changing pair of countries: `dotnet run -c Release --project src/SpeedTest -- largest MATCHES LEVEL [teams=4v4] [map=...] [story]`. Minutes are those of the middle match; in brackets how many matches had none.

| Map | Level | Matches | Length | First giant | First strike | Neither | Ends within 2 min of a strike of the winner |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Wadden Sea, 1v1 | Medium | 16 | 26 | 17 (2) | 21 (5) | 2 | 6 |
| | Hard | 16 | 17 | 15 (8) | 22 (12) | 7 | 1 |
| | Admiral | 16 | 18 | 13 (5) | 23 (13) | 5 | 2 |
| Salt Coast, 1v1 | Medium | 16 | 27 | 16 (3) | 20 (5) | 3 | 4 |
| | Hard | 16 | 38 | 14 (1) | 19 (4) | 1 | 3 |
| | Admiral | 16 | 42 | 13 (1) | 19 (2) | 1 | 3 |
| Amber Estuary, 1v1 | Medium | 16 | 23 | 16 (7) | 20 (9) | 7 | 3 |
| | Hard | 16 | 37 | 13 (2) | 19 (2) | 1 | 4 |
| | Admiral | 16 | 33 | 12 (4) | 19 (4) | 4 | 1 |
| Storm Coast, 4v4 | Medium | 8 | 44 | 16 (0) | 20 (0) | 0 | 7 |
| | Hard | 8 | 42 | 13 (0) | 19 (0) | 0 | 4 |
| | Admiral | 8 | 43 | 11 (0) | 19 (0) | 0 | 5 |

With eight players everybody has a giant: 50 to 52 of them in eight matches, and 146 to 193 strikes, one every two minutes.

**Decision: no number is changed.** Every match that lasted half an hour had a giant or a strike before that. Who sees neither has lost or won before minute 20, and there the largest things would come too late at any price.

## What does a strike break?

30 matches: 18 of eight players on Storm Coast (8 on Hard, 10 on Admiral) and 12 duels on Amber Estuary on Hard. Counted is what belonged to other sides within 170 m when the weapon was called and is gone one second after its last hit, in money. What others broke there meanwhile counts too, so it is a little too high, for all alike.

| Weapon | Strikes | Broken on average | Broke nearly nothing |
| --- | --- | --- | --- |
| Monsoon Tower | 9 | 19,100 | 0 |
| Bomber Base | 26 | 16,700 | 2 |
| Sunflower Array | 17 | 15,900 | 0 |
| Orbital Uplink | 34 | 14,100 | 0 |
| Missile Silo | 224 | 13,600 | 66 |
| Thunder Gun | 33 | 13,500 | 0 |
| High Dam Sluice | 13 | 12,500 | 1 |
| Ash Mast | 15 | 11,000 | 1 |
| Drone Hive | 17 | 10,000 | 4 |
| Dragon Battery | 3 | 6,100 | 0 |
| Submarine Pen | 2 | 2,200 | 1 |

A strike is worth one and a half to two giants. Three of ten nuclear missiles break nearly nothing: most likely they are shot down, so the answer works.

**A finding:** the computers of China and France hardly ever fire the weapon of their own country. They choose the missile instead. The two numbers at the end say nothing yet about the weapons themselves. Changing that would change every match, so it is left for a round about the computers.

## Can one answer it?

Every warning takes 11 to 30 seconds, and the white ring shows how many of them are left. What to do in that time differs:

| Weapon | The answer |
| --- | --- |
| Missile Silo, Submarine Pen | Heavy anti-air and shields near the target shoot it down: each battery stops 9 of 100, each shield 35, never more than 70 |
| Dragon Battery | The same, half as well against each rocket |
| Bomber Base | It is an airplane: every gun that reaches the sky hurts it on its way |
| Drone Hive | The same, one drone after the other |
| Thunder Gun | It stops when the gun itself is broken |
| Orbital Uplink | Leave the line. Nothing stops it |
| Sunflower Array, Ash Mast, Monsoon Tower | Leave the area while it is still only red |
| High Dam Sluice | Drive uphill, or behind higher ground |
| All | Break the building before it is loaded. Everybody sees the ground around it, through the clouds |

Nobody has played against it by hand for this page. The fairness is that of the rules, which are not changed.
