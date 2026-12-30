# An army that arrives together, and work that does not stop

The task: [next/arrive-together.md](next/arrive-together.md). Three players in a row saw their army arrive one by one, their work stop when much was ordered, and their losses far away go by unseen.

## The march

A group with an attack-move already went together (`World.March.cs`): who is ahead drives as slowly as the slowest. So the distance to the last ones stayed as it was at the start, and never got smaller. Now, on the last 400 m, whoever is far ahead goes slower than that, down to 60 % of the speed of the slowest. The last ones come up. Nobody stands. Not for a plain move, not for who was shot at in the last 5 seconds, not once somebody of the group sees an enemy, not where the sea comes soon, and not for those who are more than about 340 m behind.

**How it was measured:** `arrive` of the match tool. Mixed armies stand scattered up to 150 m around a place and get one attack-move to another, 600 to 960 m away. There stands an enemy army of the same kinds, as large. The same march is made with the new rule and without it. Storm Coast, Great Delta and Salt Coast, a third each. "Won" is: more of my army is left than of his. The gain is what is left of mine less what is left of his, in points of 100, with its standard error.

| Units | Sea | Marches | Won, new : old | Gain | From one of ten to nine of ten | There 10 s after the first shot |
| --- | --- | --- | --- | --- | --- | --- |
| 8 | low water | 501 | **252 : 216** | +7.5 ± 1.6 | 63 s, before 79 s | 87 %, before 72 % |
| 8 | usual | 501 | **220 : 175** | +7.5 ± 1.7 | 77 s, before 92 s | 83 %, before 68 % |
| 25 | low water | 501 | 238 : 244 | −0.4 ± 1.6 | 55 s, before 73 s | 80 %, before 63 % |
| 25 | usual | 501 | **188 : 170** | +3.1 ± 1.4 | 74 s, before 91 s | 69 %, before 55 % |
| 60 | low water | 180 | **80 : 65** | +4.2 ± 2.2 | 72 s, before 91 s | 59 %, before 45 % |
| 60 | usual | 180 | **68 : 56** | +5.0 ± 2.1 | 96 s, before 113 s | 47 %, before 36 % |
| 25, scattered up to 260 m | low water | 402 | **191 : 149** | +7.5 ± 1.6 | 74 s, before 100 s | 73 %, before 53 % |

- **25 units at low water win nothing by it,** though they arrive closer. In all other rows both are better, so the rule stayed for every size. That is a judgement and not a proof: with 25 units from up to 150 m both seas together give 426 : 414 of 1,002.
- **The price:** the first ones are there about 20 s later, 28 s with the wide base.
- **It helps most when the army comes from all over a wide base,** which is how people send it. Whoever stands close together from the start gains nothing (33 : 37 of 80 marches, with an earlier version).
- **Tried:** slowing down on the whole way and not only at its end. It won about the same with 8 units and nothing with 25, and cost 30 to 40 s. Waiting for those who are 700 m behind changed nothing.
- **The time of a tick** is the same: at most 0.01 ms more in these marches.

## Work without money

Every building took money for its first job. When it ran out, whoever asked for the least got it, all crawled, and nothing came for minutes. Now, with less than 60 left, **one job gets the money: the one with the least left to pay. When it is ready the next building has its turn,** so twelve cheap squads do not keep a tank waiting for ever. A new main building goes before all. With enough money nothing is different. Persons and computers have the same rule (`Match.Purse.cs`).

Ten things ordered at once and a turret after a minute (`short` of the match tool). The last one is ready at the same time as before, everything else earlier on average:

| Money a minute | On average ready after | The power plant | The first turret |
| --- | --- | --- | --- |
| 600 | 370 s, before 390 s | 74 s, before 602 s | 363 s, before 420 s |
| 1,200 | 185 s, before 211 s | 37 s, before 188 s | 181 s, before 248 s |
| 2,400 | 94 s, before 106 s | 20 s, before 81 s | 91 s, before 120 s |

**What was tried:** what was ordered first gets the money first. It was worse than before (433 s and not 390 s with 600 a minute), because one dear thing holds up all others. The first of each page first is what the game did already: with one factory each page has only one job at work.

**One sees it in the picture.** What gets the money has its colours and the time until it is paid for. What waits for money is pale, like what is too dear. The income stays where it was, and "Work stopped" comes only when really nothing goes on.

![The Mule gets the money, the Sun Chariot waits](../design/shots/arrive-short.jpg)

**Matches of the computers change by it.** The same level on both sides, one with the new rule and one with the old one:

| Matches | Wadden Sea | Nile Delta | Storm Coast | Together |
| --- | --- | --- | --- | --- |
| Hard, 220 | 55 : 45 | 34 : 26 | 23 : 31 | **112 : 102**, 6 open |
| Medium, 220 | 64 : 36 | 35 : 25 | 25 : 31 | **124 : 92**, 4 open |

The money rule and the march together against the state before, 210 other matches for each level:

| Matches | Wadden Sea | Nile Delta | Storm Coast | Together |
| --- | --- | --- | --- | --- |
| Hard, 210 | 43 : 27 | 35 : 35 | 30 : 31 | **108 : 93**, 9 open |
| Medium, 210 | 35 : 35 | 30 : 40 | 25 : 40 | **90 : 115**, 5 open |

- **So computers are about as strong as before, and not surely stronger.** All 860 matches: 434 : 402. On Medium the two tables contradict each other (124 : 92 and 90 : 115), and why is not known.
- **On Storm Coast the new state is behind in all four sets,** 103 : 133 together. That is at the edge of chance (about one in twenty), and it is a large coast with matches of 35 minutes. Watch it.
- Both sides of a match have the same rules in the game, so no side gets an edge from it.

Not counted: Easy and Admiral, the balance of the countries, more than two sides.

## Losses far away

A helper who had never seen the game got one picture of the moment (left) and could not say that anything was lost: a small dot beat for 3 seconds among other dots. Now a ring closes in on the place, and a white cross in the own colour stays for 7 seconds. No word and no sound.

![Before and now](../design/shots/arrive-fallen.jpg)

A second helper saw the cross first of all, when it was still red on red, but was only about 55 % sure that the loss was their own. After that it got the own colour. Nobody has looked at that last version with fresh eyes.

## Measure again

```
dotnet run -c Release --project src/SpeedTest -- arrive 25 501 from=20001 old=-8193 foe=100 apart=150 sea=LowWater map="Storm Coast,Great Delta,Salt Coast"
dotnet run -c Release --project src/SpeedTest -- short
dotnet run -c Release --project src/SpeedTest -- whole 60 Hard purse.old=Everybody new=-1 old=-1 from=2000 map="Nile Delta"
PARTS=short LIMIT=500 tools/screens.sh FOLDER
```
