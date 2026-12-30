# An army that arrives together, and work that does not stop

The task: [next/arrive-together.md](next/arrive-together.md). Three players in a row saw their army arrive one by one, their work stop when much was ordered, and their losses far away go by unseen.

## The march

A group with an attack-move already went together (`World.March.cs`): who is ahead drives as slowly as the slowest. So the distance to the last ones stayed as it was at the start, and never got smaller. Now, on the last 400 m, whoever is far ahead goes slower than that, down to 60 % of the speed of the slowest. The last ones come up. Nobody stands. Only on ways of more than 450 m in a straight line, so an order near by is obeyed exactly as before. Not for a plain move, not for who was shot at in the last 5 seconds, not once somebody of the group sees an enemy, not where the sea comes soon, and not for those who are more than about 340 m behind.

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
- **Does it feel like tanks that do not obey?** 12 units, no enemy (`arrive obey`): near by, up to 400 m, nothing is different (98 s and 97 s). On 700 m the first one drives slower than 70 % of the slowest for 36 of its 209 s, all of that on the last part. Before the rule was only for long ways, a group that stood 130 m apart and was sent 250 m had its first one crawl for 19 s. By hand, in a match against Easy on Storm Coast: six orders near by and one across half the map. The near ones set off at once, and the far column never stood. The renderer here gives too few pictures to judge how it feels in motion.
- **A shorter or gentler last part gives the gain away.** The same 501 marches with 8 units, the old rule wins 227: with 400 m and 60 % 249, with 250 m and 60 % 234, with 250 m and 75 % 224. With 25 units from a wide base, 252 marches, the old rule wins 95: 116, 108, 107.
- **Tried:** slowing down on the whole way and not only at its end. It won about the same with 8 units and nothing with 25, and cost 30 to 40 s. Waiting for those who are 700 m behind changed nothing.
- **The time of a tick:** computers do not have these rules, so a match of eight Admirals costs what it did. Even with both rules for all eight the worst half minute of ten is 1.1 ms a tick and not 1.0 (`ticks usual both`, one match), and no tick takes more than 40 ms.

## Work without money

Every building took money for its first job. When it ran out, whoever asked for the least got it, all crawled, and nothing came for minutes. Now, with less than 60 left, **one job gets the money until it is ready** (`Match.Purse.cs`), in this order:

1. a new main building,
2. what earns: extractor, refineries, gold truck,
3. the other buildings of the base,
4. the army and the defences by turns: next is where the money that a building has had since it got short and the price of its thing are the least together. So cheap things come first, and twelve cheap squads do not keep a tank waiting for ever.

With enough money nothing is different. **Only people have this rule, and only their armies close up on the march.** Computers go on as before, see [Whole matches](#whole-matches-and-why-computers-stay-as-they-were).

Ten things ordered at once and a turret after a minute (`short` of the match tool). The last one is ready at the same time as before, the others on average earlier:

| Money a minute | On average ready after | The power plant | The first turret |
| --- | --- | --- | --- |
| 600 | 338 s, before 390 s | 57 s, before 602 s | 383 s, before 420 s |
| 1,200 | 169 s, before 211 s | 29 s, before 188 s | 191 s, before 248 s |
| 2,400 | 86 s, before 106 s | 15 s, before 81 s | 95 s, before 120 s |

**One sees it in the picture.** What gets the money has its colours and the time until it is paid for. What waits for money is pale, like what is too dear. The income stays where it was, and "Work stopped" comes only when really nothing goes on.

![The Mule gets the money, the Sun Chariot waits](../design/shots/arrive-short.jpg)

### The first version was wrong, and Easy showed it

It dealt out turns by things, with nothing in front. Matches between computers looked fine on Nile Delta, but the beginner of [first-hour.md](first-hour.md) who saves for 40 units won 36 and not 51 of 128 on Easy. The money went into units before it went into what earns: he had 3.0 extractors and not 3.6 at minute 15. The old rule had put the base first without anybody knowing, because it went through the queue from the oldest job on, and buildings stand there longest.

| Easy, wins of 128, the beginner who attacks at once + the one who waits for 40 | Matches from 12001 | Matches from 18001 |
| --- | --- | --- |
| Before | 102 + 51 | 103 + 40 |
| Turns by money, nothing in front | 77 + 23 | |
| The base first, but computers and beginner do not see that a thing waits | 89 + 44 | |
| What is ordered first is paid first | 91 + 10 | |
| This order, for people and computers | 111 + 53 | 100 + 52 |

The last column was counted for that version only, so it is not chosen by it: 152 of 256, and 143 before.

**As it is now, for people only:** 108 + 57 from 12001 (102 + 51 before), and 107 + 55 with new seeds from 24001 (98 + 38 before). So on Easy he wins 162 of 256 new matches and not 136, 63 % and not 53 %.

With the rule for both sides, a beginner who looks at the number of his money and not at the state of each job: 159 and 163 of 256.

### Whole matches, and why computers stay as they were

Two computers of one level, 200 matches in each row, each seed played from both sides, one rule alone against the state before. Seeds from 9000.

| Coast, level | The march: new : old | The money: new : old |
| --- | --- | --- |
| Storm Coast, Medium | **76 : 105** | **77 : 102** |
| Storm Coast, Hard | **71 : 94** | **72 : 98** |
| Nile Delta, Medium | 100 : 100 | 107 : 93 |
| Nile Delta, Hard | | 113 : 87 |
| Wadden Sea, Medium | | 122 : 77 |

- **The march is to blame on Storm Coast,** on both levels: 147 : 199 together, 2.8 standard errors. It wins nothing on Nile Delta either. The reason was not found, only the fact. A computer gathers its army before it attacks anyhow (`Builder`), so there is little to win for it.
- **The money depends on the coast:** 149 : 200 on Storm Coast, 342 : 257 on the two others.
- **Computers lose by both on Storm Coast. People keep both,** because they do what computers do not: they send armies from all over a base, where the march wins 191 : 149, and they order much at once, where the money brings things on average 13 to 20 % earlier. What these rules do for real people in whole matches is not measured, only for the beginner of the match tool on Easy.
- **Who is a person is said by the set-up,** which is the same on every computer of a match together, in a save and in a replay. When a computer stands in for a lost player, that army keeps the rules of people on all machines (`PurseTests`).
- So both are off for all computers, on every level (`Match.cs`). Nothing a computer does is different from before, and the balance of the countries, counted between computers, stays what it was. Checked with `prints`: all matches between computers have the same fingerprint as without this branch. Only missions have another one, because a person plays in them.
- With `old=-32769` and `purse=Turns purse.old=Everybody` both can be counted again.

## Losses far away

A helper who had never seen the game got one picture of the moment (left) and could not say that anything was lost: a small dot beat for 3 seconds among other dots. Now a ring closes in on the place, and a white cross in the own colour stays for 7 seconds. No word and no sound.

![Before and now](../design/shots/arrive-fallen.jpg)

Three fresh helpers, one picture each: with the dot one gave 40 % that something of his was lost, with a red cross 55 %, with the cross in the own colour 65 %, and that one said by himself "one of my units died there". It is still no certainty, and one still picture does not show the ring that closes in.

## Measure again

```
dotnet run -c Release --project src/SpeedTest -- arrive 25 501 from=20001 old=-32769 foe=100 apart=150 sea=LowWater map="Storm Coast,Great Delta,Salt Coast"
dotnet run -c Release --project src/SpeedTest -- short
dotnet run -c Release --project src/SpeedTest -- arrive obey units=12 apart=130 map="Storm Coast,Salt Coast"
dotnet run -c Release --project src/SpeedTest -- beginner 128 Easy style=hoarder from=18001 [before]
dotnet run -c Release --project src/SpeedTest -- ticks minutes=10 teams=1v1v1v1v1v1v1v1 [usual] [both]
dotnet run -c Release --project src/SpeedTest -- whole 200 Medium purse=Turns new=-32769 old=-32769 from=9000 map="Storm Coast"
dotnet run -c Release --project src/SpeedTest -- whole 200 Medium new=-1 old=-32769 from=9000 map="Storm Coast"
dotnet run -c Release --project src/SpeedTest -- prints minutes=12
PARTS=short LIMIT=500 tools/screens.sh FOLDER
```
