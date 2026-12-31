# The sea decides

What was asked: [next/sea-power.md](next/sea-power.md). A player who was told to win at sea won with aircraft alone. This page says what we found, what changed, and what it does.

## For players

- **High water carries the guns.** While the sea is high, ships and Harpoon Piers reach a quarter further: a Lamplighter 87 m and not 70 m, a Groundswell 137 m and not 110 m. They fire over the shore into the middle of a base. Submarines do not reach further: their torpedoes run in the water.
- **You can plan it.** Select ships: the inner line is what they reach now, the outer line of dots what they will reach at high water. Every enemy building that they can hit from there has a ring, orange when they reach it already.
- **You see it happen.** When the sea is high, one line grows around all your warships, as far as they reach from now on, and fades.
- **You can see it coming.** Point at an enemy ship: the same lines show what of your base it reaches.
- **What stops a fleet:** a Harpoon Pier (it gains the same at high water), submarines and small boats, bombers, and a Siege Mortar, which outranges every ship. And the clock: when the sea leaves, the reach goes back, and a ship on the flats lies still until the water comes.

![Five Lamplighters at high water: the line around all of them, and what they hit](../design/shots/sea-power-reach.jpg)

Played by hand on Wadden Sea against Easy: five ships at the end of high water. The line lies around the whole base.

![At high water a fleet fires over the sea wall into a base](../design/shots/sea-power-landing.jpg)

From a real match between two computers on Hard (Wadden Sea, slow sea, seed 33, 27:50): eleven shells and missiles of France are in the air, some from further away than the same guns reach without the high water. Nobody is ashore in it.

![A building that ships hit: fire out of the wall, pieces that fly, black smoke](../design/shots/sea-power-hits.jpg)

**What a ship hits ashore burns.** Fire comes back out of the wall, bricks fly, and black smoke stands over the place for some seconds. Shells of ships are thicker than those of tanks and leave a line in the air.

## The moment in the usual match

The usual match begins at high water (docs/middle-game.md). On the large coasts the low ground is open from minute 6 to 11, and the next high water comes at minute 14. On a coast for two all this is four minutes earlier: high water comes at minute 10. Two computers on Hard, slow sea:

| Coasts | Armed ships for each player when that high water begins | Matches in which ships fight or shell a base while it lasts |
| --- | --- | --- |
| Large (Storm Coast, Salt Coast, Northern Fjords, Coral Isles), 48 matches, 41 of them that long | 4.9 | 41 of 41 |
| Small (Wadden Sea, Strait of Malacca, White Sea), without the early yard, 32 matches that last so long | 0.0 | 5 of 32 |
| Small, with an early yard for every third commander, 32 such matches | 0.5 | 14 of 32 |

- **The large coasts with and without the sea rules,** the same 48 matches on the neighbouring places that the game gives (`UsualSeats`): a base under the fire of ships in 63% and not 46%, 27 seconds of it and not 15, 2.4 buildings that fall and not 1.2. A battle at sea in 85% and not 78%. (An older count here had the players as far apart as possible.)
- **Every third commander on a small coast builds his yard right after the tech building.** Ships reach a base there only at high water, so before nearly nobody came. It makes no commander weaker: that side won 54 of 111 (counted with high water at minute 14).
- **The yard costs what it did.** For 1,200 and in 20 seconds, tried alone, there were no more ships at minute 14 (0.9 against 0.8) and no more fights.
- On the small coasts this is still less than every second match.
- **For persons a fleet can be too much:** in two last battles of a war on Northern Fjords, played by hand with the rules before these, 9 and 16 warships came into the lake beside the main building and won alone. Ships reach further now, so this wants a look by hand.

## What we found

Two computers on Hard, one against one, at most 45 minutes.

- On the coasts for eight, ships are a sixth to a quarter of the army, and only one in eight ever hit a building. Of 48 matches with an end on Storm Coast and Salt Coast a fleet decided one. (It decides when ships did half of the harm to the buildings that make something.)
- **High water changed nothing for a gun.** There most bases lie 110 to 130 m from the nearest water, at low and at high water alike (`SpeedTest -- shores`). The moment the game is named after did not exist for ships.
- **Ships are stopped by ships:** seven to nine of ten on the large coasts. On the small ones aircraft, land and ships share it. The Harpoon Pier sinks hardly anything.
- **The yard** is there after 7 to 10 minutes on the large coasts, and after 9 to 14 on the small ones, there in about two of three matches. Of 99 yards that fell, 41 fell to ships, 38 to aircraft and 20 to land units. Ships destroy about their own price, so a yard is worth it, but no more than a factory.
- **By hand against Medium:** whoever builds the yard first is attacked on foot at 4:40, still at low water, and loses his power plants. Going to sea begins after the first defence.
- **By hand against Hard, with the plan to win at sea: lost,** see below.
- **The fleet of the computer was sent out and called home every four seconds while the sea fell,** for two minutes and more. It stood still and ran aground. Test: `SeaPowerTests`.

## What was changed

| What | Where | Why |
| --- | --- | --- |
| Ships and piers reach 25% further at high water, submarines do not | `World.SeaPower.cs` | One number, for everybody, at a moment that the clock and the voice announce already |
| A fleet that would come up to four minutes before high water waits and comes with it | `Builder.Fleet.cs`, `WaitsForHighWater` | A computer that knows the moment is one that a player has to fear at the moment. Before the first high water nobody waits, so that the first ships meet early |
| It chooses its goal by what it will reach then | the same, `_comes` | Else it would never see what only high water opens |
| A ship over ground that falls dry goes to the next deep water, and sails on from there | the same, `IsLate` | It no longer turns round again and again. Before: about 40 times in 16 minutes. Now: at most 3, over eight matches. Ships that protect others keep to it too |

Tried, and out again: **a fleet that gathers three or four ships before a long voyage.** Its side won 17 of 29 against the old way. But when both sides did it they waited for each other: of 48 matches on the large coasts with a moving sea only 21 ended in time, against 29 without any of these rules. With a gathering of one minute it was 24, with none 29 again.

Decided:

- **At high water and not by the height of the water.** A range that grows each second is a number nobody can plan with.
- **Piers too,** so that the answer on the shore does not become useless at the very moment it is needed.
- **Ships do not get stronger,** neither tougher nor cheaper: no price and no table changed.
- **A ship on the flats** stays as it was: it shoots and does not move. Ships lie aground for about a tenth of the time on the large coasts, and 2 to 4% of what is lost at sea is lost there.
- **With a sea that stands still** at high water the longer reach is always there, at low water never.

## Measured

**Do fleets still fight?** Yes, as much as before. 48 whole matches each (Hard, one against one, Storm Coast, Coral Isles and Salt Coast, slow and normal sea, at most 35 minutes), for each match:

| | Old rules | New rules (73f215e1) | New rules now |
| --- | --- | --- | --- |
| Ships sunk | 33.4 | 33.0 | 33.5 |
| Volleys of ships | 736 | 755 | 773 |
| Buildings that ships destroyed | 4.3 | 4.6 | 5.4 |
| First battle at sea, half of the matches by then | 12.6 min | 12.8 min | 12.8 min |
| Ships that do nothing, of the time | 4% | 9% | 10% |
| Matches with an end | 16 | 19 | 19 |

**Hunters:** with a longer reach two Morays that wait won only 25 of 60 against three Pikes, before 41. All other pairs stayed as they were. That is why submarines are left out.

**Sharp battles:** of the twelve only A Road of Ice changed. Its ships now come ten seconds later, stay 45 seconds and wait further out.

**Missions:** all of all campaigns and those for two, on Medium, Hard and Admiral, 30 plays each with the sea rules and without them (`SpeedTest -- missions count`). In most of them no ship meets high water and nothing changes. Elsewhere the difference is at most 5 of 30, in both directions, which is chance. Two became harder, and each was repaired in its own file, not in the rule:

| Mission | Without the rules, won of 30 | With them | Repaired |
| --- | --- | --- | --- |
| Cold Post, Hard | 22 | 15 | 25 |
| Cold Post, Admiral | 18 | 12 | 15 |
| The Wrong Light, Admiral | 19 | 12 | 18 |

- **Cold Post** has one Lamplighter more.
- **The Wrong Light:** the boats that guard the way to the light reach further, and the submarines of the player do not. On Admiral he has two boats more, and the patrols come every 58 seconds and not every 50.

**New rules against old, in the same match** (Hard, slow sea, sides changed every other match): the side with all of them won **24 of 38** that ended in 45 minutes. 22 of 60 had no end. Chance alone gives that or more about once in fourteen, so it is likely but not certain that they help.

| Coast | New side won |
| --- | --- |
| Northern Fjords | 10 of 13 |
| Salt Coast | 8 of 14 |
| Storm Coast | 6 of 11 |

**Both sides before, both sides after,** 8 matches on each of the five coasts (Storm Coast, Salt Coast, Northern Fjords, Strait of Malacca, Wadden Sea):

| Sea | A fleet decided, before | After |
| --- | --- | --- |
| Normal and slow | 3 of 56 with an end | 2 of 48 |
| Stands at high water | 10 of 38 | 16 of 35 |

- **Between two equal computers the sea still does not decide while it comes and goes.** Both fleets are better now, and they stop each other. It decides more often only where high water stays.
- **As many matches end as before:** 29 of 48 on the large coasts with a normal and a slow sea, within 45 minutes, with these rules and without them. The table above still has the gathering in it.
- **The time of a tick** with eight computers on Salt Coast, 14 minutes, two matches each: 1.07 and 0.99 ms, before 1.05 and 1.07.
- **Drawing the lines** takes about 0.15 ms for each picture with 40 ships chosen, in a crowded fleet. That was with 900 strokes at most, now it is 3,000.
- **The countries:** the usual match on Hard, one against one, 100 matches for each country on Wadden Sea, White Sea and Nile Delta together. The first two rows have the same dice and begin at high water as the large coasts do, the third begins as the game does now. One number can be about 5 points off, and twice that is possible.

| | United States | France | Germany | Pakistan | Ukraine | Russia | China | Egypt | North Korea | Iran |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Without the sea rules | 17% | 45% | 30% | 37% | 69% | 72% | 66% | 67% | 45% | 52% |
| With them | 20% | 41% | 31% | 38% | 65% | 65% | 64% | 71% | 50% | 55% |
| With them, new start of small coasts | 40% | 51% | 45% | 51% | 87% | 65% | 50% | 44% | 30% | 37% |

  The sea rules move no country by more than chance. But Ukraine, Russia, North Korea and Iran lie outside 40 to 60, for other reasons: that is for the thread balance.

## By hand against Hard

Slow sea, always with the plan to win with ships. Clicks took seconds on this computer, so a quick person does better than this.

1. **Wadden Sea from the start:** given up at 8:00. Tanks came over the flats at low water. One vent against five was left, and the first Lamplighter was minutes away.
2. **Strait of Malacca from the start:** given up at 3:05. Four vehicles stood in the base before the yard did.
3. **Malacca, an Admiral of the computer led until 14:00:** given up at 15:32. The Harbour Command fell in the attack that was already going on.
4. **Wadden Sea, an Admiral led until 5:00, then to the end: defeated at 16:51.** Yard at 9:10, first Lamplighter at 10:30, high water over at 13:00. Four ships were the most at one time. They sank a transport and chased a raider that had already burned an extractor. Bombers took the yard, then the big bomb hit the base, and eight vehicles crossed the dry flats.

Then twice more, with the sea of the usual match (high water at the start and again at 14:00):

5. **Wadden Sea, an Admiral led until 5:00:** given up at 6:50. Four extractors, but the turret in the east fell to tanks over the flats before the yard was paid.
6. **Storm Coast, an Admiral led until 13:30, half a minute before high water:** given up at 15:32. 53 units, five Lamplighters. They sailed when the sea came, the long way around the south. Two of them were sunk within 50 seconds, and none came to the Russian base. At 14:22 the big bomb of the enemy fell on the base and took nearly all of it.

What that says:

- **The great moment did not come for the one who plays by hand.** With the old start the first high water (8:00) was too early for a fleet, and the second one (24:00) after the match. With the new start the hour is right: at 13:30 there was a fleet, and the clock said it to the second. But a fleet that only sails when the sea comes needs most of the high water for the way, and damaged ships that leave one by one are lost one by one.
- **The big bomb took the moment away.** It fell 22 seconds after high water began, and it did more than any fleet could. That was no chance, see below.
- Ships alone do not win against Hard: they come after the ground is held.
- **What ships did was clear.** The lines, "ship in danger" and "would wait for deep water, there in 8:41" said in time what the sea would do. Whether it is clear why a base burns under the guns of a fleet was seen only against Easy.
- **A cheaper and quicker yard was tried** and brought nothing, see above.

## For 0.28: a fleet that comes in time

**The first big strike waits for the end of the first high water.** In the usual match nobody can use a weapon of mass destruction for the first time before the first high water after the start is over: minute 19 on the large coasts. The clock shows that time from the moment the building stands. Later strikes, prices and power stay as they were. Missions, other speeds of the sea and a sea that stands still have no such wait (`Match.FirstStrikeAt`).

Why: the first strike came right at the moment of the fleets. `SpeedTest -- bombs`, one against one, half of the matches by then:

| | High water | First strike | Before or during it |
| --- | --- | --- | --- |
| Hard, large coasts, 72 matches | 14 to 19 | 13:30 to 14:12, by coast | 72 of 72 |
| Medium, large coasts, 72 matches | 14 to 19 | about 16:00 | 64 of 72 |
| Hard and Medium, small coasts, 144 matches | 10 to 15 | after minute 20 | 1 of 144 |

The table above had the players far apart. From here on they stand on the neighbouring places of the game. The same matches with the wait and without it (`atonce`), at most 45 minutes:

| | Without the wait | With it |
| --- | --- | --- |
| First strike before or during the high water, Hard, 96 matches on four large coasts | 79 | 0 |
| No strike at all, because the match was over | 17 | 30 |
| Matches with an end | 86 | 76 |
| Average length | 25 min | 28 min |
| Who fired first won | 48 of 69 | 28 of 46 |
| NATO won, one against one, Hard, 200 matches on Storm Coast and Salt Coast | 83 of 172 | 77 of 162 |
| NATO won, two against two, Medium, 112 matches on Storm Coast and Great Delta | 55 of 92 | 55 of 92 |
| NATO won, two against two, Hard, the same coasts | 40 of 89 | 49 of 90 |

- **The price:** matches take about three minutes longer, and one in ten more has no end after 45 minutes. A big bomb is something that ends a match.
- Whoever is ahead has the strike first, so it does not decide alone.
- **The unions** stay where they were, but for two against two on Hard: 54% and not 45%, nearly all of it on Great Delta. That can be chance.
- On small coasts nearly nothing changes, the building comes too late there.

**The clock shows when the fleet arrives.** With warships chosen a small ship stands on the curve of the sea: at the place under the mouse, or where they are going. Green: they come with the high water. No words, no voice. Over ground that nobody has seen it measures only the line on the map and is paler, so it gives nothing away.

![The small ship on the clock: this fleet will be there in the middle of the high water](../design/shots/sea-power-arrival.jpg)

**Sailing together needs no new order.** The attack-move does it for ships too. Two fleets of the same kinds, the attacked one 80% as large, 300 voyages each (`SpeedTest -- arrive 6 300 ships`):

| Ships | Won with it | Without the last part of the rule | Without the whole rule |
| --- | --- | --- | --- |
| 6, from 90 m around | 284 | 274 | 261 |
| 6, from 250 m around | 284 | 275 | 260 |
| 10, from 250 m around | 257 | 236 | not counted |

**By hand,** Storm Coast, Hard, an Admiral of the computer led until 8:00, then ships were the plan. All lost:

1. **Twelve Lamplighters at 14:18,** in a battle at sea as the water stood highest. But 15,000 money lay there unspent and the base had hardly a turret: tanks took the main building at 14:41.
2. **Eight ships sailed as one fleet** and were in the strait before the enemy at 14:50, as the clock had said. There they met his fleet and sank two of it. The strikes of both sides fell after 19:00, and both bases still stood. At 22:20 helicopters took an army that had nothing against aircraft.

![The second match by hand, 15:09: the fleet meets that of the enemy in the strait at high water](../design/shots/sea-power-hand.jpg)

3. **Neighbouring places, as the game deals them** (the two above had the bases far apart): given up at 13:19. Yard at 9:00, five Lamplighters at 12:00, and the main building fell to tanks and helicopters before the water was high.

- **The moment is there now:** a fleet, a battle at the hour the clock says, and no bomb before it. It did not win the match.
- **The yard and the bombers:** with two Skyguards beside it, it still stood at 15:29 in the first match, when the base around it fell. Tanks took the one in the second, from the flats. No number was changed for that.
- **The aim, one of three won by a person, is not reached.** Each time something on land or in the air decided, not the fleet. With neighbouring bases the first job of a player is to live until minute 14.

## Not done, not proven

- Of the other two matches by hand only parts were played: Medium until minute 5, Easy until minute 15. No match by hand was won with ships.
- The first battle at sea does not come earlier than with the old rules. The yard stands after seven minutes, and that decides it.
- Not counted: very slow and low water after the change, the countries on the large coasts (too slow for this evening), teams, and whole matches on Medium and Admiral.
- That a player understands the lines without help has only been judged from pictures.

## For builders

- `world.IsHighWater`, `world.RangeOf(i)` (what a unit reaches now, with it), `world.RangeAtHighWater(player, type)`. Never compute it from `UnitType.Range`.
- `game/Battle.SeaPower.cs` draws the lines, for 16 ships at most.
- **Matches with ships are not the ones of before,** so old replays with ships end differently. The expected fingerprint of the crowd is the same: it has no high water with ships in reach.
- **Measure:** `SpeedTest -- seapower 8 Hard maps="Storm Coast" seas=Slow [kinds] [lift=none|half|tide|fleet|all]`. `half`, `tide` and `fleet` take one of the rules away from one side of each match, `all` takes all of them, `none` from both.
- **Find a salvo for a picture:** `SpeedTest -- seapower 30 Hard moments maps="Wadden Sea" seas=Slow from=15`, then `tools/look.sh` with the words it prints and `--teams=1v1`. The countries belong to the seed: with others it is another match.
