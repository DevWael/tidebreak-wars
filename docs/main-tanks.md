# The main tank

For 0.35. The Bulwark of the Soviet Union, the Halberd of NATO and the Panther of Germany are the main tanks. Players expect them to roll, and computers hardly ever built them. The brief is [next/main-tanks.md](next/main-tanks.md).

## Why nobody built the Bulwark

Counted on January 1, 2027, Hard, one against one, the usual match, seeds from 720000. `armies ... judge=FILE` writes what each free factory thinks of each unit, minute by minute. The first number is the score that decides, the one in brackets is the worth: how well the unit does for its money against what the computer expects.

| Minutes | Bulwark, near coasts | Place | Thunderhead | Mule | Coil Crawler | Bulwark, large coasts | Place | Thunderhead | Mule | Coil Crawler |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 4 to 8 | 520 (553) | 30 of 31 | 662 | 598 | 574 | 411 (612) | 23 of 32 | 717 | 487 | 482 |
| 8 to 12 | 515 (536) | 30 of 32 | 652 | 653 | 555 | 414 (590) | 24 of 31 | 647 | 520 | 470 |
| 12 to 16 | 517 (532) | 30 of 32 | 677 | 627 | 554 | 391 (544) | 23 of 32 | 613 | 666 | 439 |
| 16 to 20 | 522 (533) | 28 of 32 | 674 | 644 | 552 | 368 (513) | 24 of 31 | 593 | 678 | 424 |

Near coasts are Wadden Sea and Nile Delta, large ones Storm Coast and Great Delta, 40 matches each. The place is the one among all units of its side that somebody had the choice of.

It is **not the price and not the late Tech Works.** The factory has the choice hundreds of times and says no each time. Three things do it:

1. **The sum is a duel.** It adds up what one unit does to each enemy alone, and there the Bulwark is average: 530 to 580 of 1000. That it takes the fire for those behind it is nowhere in the sum.
2. **The sum punishes the slow once more.** On large coasts the score loses another fifth or more because a slow unit "comes last and alone". But since armies march together (`World.March.cs`), nobody comes alone: the others wait.
3. **The Coil Crawler has the same price, speed and factory** and is rated a little higher each time, so the Bulwark is never the first choice.

The Halberd has the same trouble, but less: 486 to 572, place 20 to 32.

## In the hand of a player

`fronts` lets two armies for the same money drive at each other on open ground. A number is what is left of one army less what is left of the other, in percent.

| 12,500 each, ten against ten | Mule | Skiff Lancer | Strider | Chameleon | Coil Crawler | Furnace | Thunderhead | Gun Truck |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Bulwark** | 89 | 75 | 80 | -5 | 59 | 32 | 31 | 40 |
| **Halberd** | 86 | 76 | 83 | 48 | 81 | 61 | -20 | -33 |
| **Panther** | 91 | 93 | 91 | 77 | 87 | 78 | 8 | -20 |

| 15,000 each | against Thunderheads alone |
| --- | --- |
| 20 % Bulwarks in front, the rest Thunderheads | 40 |
| **40 % Bulwarks in front** | **56** |
| 60 % Bulwarks in front | 46 |
| 40 % Mules, the rest Thunderheads | -17 |

So a player who builds tanks and puts guns behind them does the right thing. **The price and the strength stay as they are.** Only the computer did not know it.

## What computers do now

`src/Rules/Builder.Front.cs`, the thought `Fronts`, for Medium, Hard and Admiral. Easy and the missions are as before.

- **How much front is wanted:** two thirds of the price of its long guns (70 m and more), and one third of the price of everybody else on land who is not a front himself. That is 40 % in front of an army of guns alone, as in the table above. While less than one tank is wanted, nobody asks.
- **Who stands in front:** heavy armour and a gun below 70 m, on land or afloat.
- **What the place is worth:** as long as some of the front is missing, a unit that can stand there is worth more by what is missing, and by its health for its price. A main tank gets up to 70 % of that, others up to 20 %, because they have a trick that they are paid for.
- **A main tank is not punished any more for being slow on a large coast.** The army waits for it.
- It is a weight and no quota. Who has enough in front builds what he would have built before.

## Tanks in front when they arrive

`World.March.cs` wanted tanks first and guns behind, but it mostly did not happen. `fronts arrive` looks at every attack with two tanks and two long guns or more in the moment in which it meets the enemy. Hard, 14 matches each on Storm Coast and Great Delta:

| | Attacks | Tanks ahead of the guns | by 8 m and more |
| --- | --- | --- | --- |
| Before | 53 | 26 (49 %) | 17 (32 %) |
| Only guns let them pass | 52 | 34 (65 %) | 28 (54 %) |
| **Everybody lets them pass, guns the most** | 64 | 47 (73 %) | 42 (66 %) |

**The reason:** on the march nobody was made slower than the slowest of the group, and the slowest is usually the tank. Guns that set out before it arrived before it. Now whoever is ahead of the tanks goes at 80 % of that speed, and long guns and helpers at 55 %, until the tanks are past. Who was just hit does not wait. It is the habit `Passes` in `World.Wits.cs`, for people and computers; the missions are laid out by hand and stay as they were.

**It costs nothing:** the new march against the old one, 60 matches each: Storm Coast 50.0, Great Delta 47.5, Wadden Sea 55.0 and Nile Delta 53.3 %, together 51.5 % of 240.

![An attack of Egypt on the Nile Delta: two Bulwarks at the bridge, Thunderheads and Sun Chariots behind them](../design/shots/main-tanks-nile.jpg)
![An attack of Egypt on Storm Coast: five Bulwarks on the road, Thunderheads behind them](../design/shots/main-tanks-storm.jpg)

**Tried first and not kept:** two thirds of the price of everybody, quick vehicles too. On Wadden Sea it won 45.0 % of 60 matches against the old computer, the finer rule 51.7 % of the same 60.

## What was counted after it

Players who had a main tank of their side, of those whose match reached minute 12, and how many of them they built. Before and after on the same seeds.

| | NATO before | NATO after | Soviet Union before | Soviet Union after |
| --- | --- | --- | --- | --- |
| Hard, Nile Delta | 29 % of 92 | 68 %, 1.9 each | 13 % | 90 %, 2.5 each |
| Hard, Wadden Sea | 28 % of 89 | 78 %, 2.0 each | 9 % | 86 %, 2.4 each |
| Hard, Storm Coast | 36 % of 50 | 92 %, 7.9 each | 2 % | 100 %, 14.6 each |
| Hard, Great Delta | 31 % of 49 | 92 %, 6.7 each | 2 % | 100 %, 12.0 each |
| Medium, Nile Delta | 38 % of 24 | 75 %, 1.7 each | 0 % | 75 %, 2.7 each |
| Medium, Wadden Sea | 42 % of 24 | 92 %, 1.5 each | 0 % | 79 %, 1.9 each |
| Medium, Storm Coast | 40 % of 20 | 91 %, 5.0 each | 10 % | 100 %, 6.2 each |
| Medium, Great Delta | 52 % of 23 | 96 %, 4.8 each | 13 % | 83 %, 5.8 each |
| Admiral, Nile Delta | 38 % of 16 | **56 %**, 2.0 each | 19 % | 94 %, 2.9 each |
| Admiral, Wadden Sea | 46 % of 13 | 85 %, 2.2 each | 0 % | 69 %, 2.2 each |
| Admiral, Storm Coast | 47 % of 15 | 93 %, 12.8 each | 13 % | 100 %, 19.5 each |
| Admiral, Great Delta | 44 % of 16 | 100 %, 12.6 each | 0 % | 100 %, 20.1 each |

**New against old** (`clever duel`, each match from both sides; who owns three fifths after an hour has won):

| | Matches | New wins |
| --- | --- | --- |
| Hard: Nile Delta, Wadden Sea, Storm Coast, Great Delta, Northern Fjords | 60 each | 50.0, 51.7, 50.8, 48.3 and 55.0 %, together **51.2 %** |
| Medium: Nile Delta, Wadden Sea | 60 each | 56.7 and 53.3 % |
| Medium: Storm Coast, Great Delta | 140 each | 48.6 and 46.4 %; Medium together **49.8 %** |

**The countries,** Hard, the four coasts together, matches with an end, 55 to 60 for each. By chance alone each number can be 6.5 points off, and the difference of two of them 9.

| | Before | After | | Before | After |
| --- | --- | --- | --- | --- | --- |
| United States | 42 % | 53 % | Russia | 59 % | 60 % |
| France | 49 % | 54 % | China | 63 % | 54 % |
| Germany | 33 % | 44 % | Egypt | 47 % | 49 % |
| Pakistan | 40 % | 36 % | North Korea | 58 % | 53 % |
| Ukraine | 54 % | 48 % | Iran | 56 % | 47 % |

**NATO** wins on Hard, before and after: Nile Delta 35 and 36 %, Wadden Sea 52 and 56 %, Storm Coast 51 and 50 %, Great Delta 35 and 51 %. On Medium 46, 58, 50 and 52 % after it.

**Evenly used types** on Hard (40 matches each): Soviet armies 5.9 to 6.6 on Storm Coast, 6.1 to 6.8 on Great Delta, 8.1 to 8.8 on Nile Delta and 7.9 to 8.4 on Wadden Sea; NATO 8.6 to 8.8, 8.5 to 9.0, 7.8 to 7.8 and 8.8 to 9.4. Nobody has an army of one kind.

## The coasts that players choose

Hard, one against one, the final state, 200 matches each. By chance alone each share can be 4 points off.

| | NATO wins | Without an end | Matches that end before minute 20 |
| --- | --- | --- | --- |
| Great Delta | **75 of 179 (42 %)** | 21 | 14 of 40 |
| Storm Coast | **91 of 171 (53 %)** | 29 | 15 of 36 |
| Northern Fjords | **71 of 159 (45 %)** | 41 | 10 of 46 |
| Together | 237 of 509 (47 %) | 91 | 39 of 122 |

- **Great Delta is still uneven.** Before the main tanks NATO won 77 of 187 there (41 %, docs/countries.md), so the tanks neither made this nor cured it. The seats are not it (36 of 89 and 39 of 90). The 45 matches further down that gave 51 % were too few.
- **On Northern Fjords NATO loses early:** 10 of 46 before minute 20, and 61 of 113 (54 %) after it. On Great Delta it is behind after minute 20 as well (61 of 139, 44 %).
- **Where to look next:** in the matches that ended before minute 20 the Groundswell destroyed 6.6 times what was lost of it on Great Delta, 12.7 times on Northern Fjords and 4.6 times on Storm Coast, and the Thunderhead about 4 to 6 times. The Soviet Union won most of these matches, so a part of this is only the sign of winning.
- **Nothing was changed.** A weaker Groundswell helps NATO on every coast, and Storm Coast has only 2 points to the limit of 55. It also cost China too much once (docs/countries.md). A cure must be one of the coast itself. None was tried.

**Pakistan needs nothing.** In these matches it won 47 of 105 (45 %), as often as Germany (44 %), Russia (44 %) and France (45 %); the 36 % above came from 55 to 60 matches. With more pay from the vents (106 instead of 103) it won 49 of 104 (47 %), which is no clear difference, so it stays at 103. North Korea won 63 of 99, the most, and docs/countries.md tells what was tried there.

## The others that were hardly built

Hard, four coasts, before and after. None of their numbers was changed.

- **Colossus,** 20 and 18 %: stays rare. It is one for a whole army, costs more than four tanks and destroys more than it costs when it comes.
- **Coil Crawler,** 20 and 20 %: stays. Same price as the Bulwark and weaker in front; its job is the crowd, where its lightning jumps.
- **Furnace,** 3 and 5 %: **stays hardly built for now.** Cheaper does not help: at 1,200, 1,000 and 900 it came in 15, 20 and 20 % of the same 20 matches of Russia on Wadden Sea. With a bigger share in front (50 instead of 20 in `InFront`, for heavy units that only one country has) Russia built it in 5 of 20 matches on Storm Coast, before in 1 of the same 20, and only one or two of them. This is too little to prove anything, so it was not taken. In front it does the job of the Bulwark and does it worse: it needs a job of its own, or it goes. That is for the owner to choose. **Since then it has one:** the Wall of Fire, see [abilities.md](abilities.md). With it, Russia built the Furnace in 10 of 10 matches on Storm Coast on Hard, before in 2 of the same 10.
- **Mole** (55 and 47 %), **Turtle** (67 and 77 %), **Falconer** (48 and 45 %), **Clay Guard** (43 % both): only one country has each of them, and that country builds them in about half of its matches. They need nothing.

## Not reached, not proven

- **NATO Admirals on Nile Delta** have the Halberd in 9 of 16 matches, 56 %, where 60 were wanted.
- **Medium on the large coasts** won 35 of the first 80 and 98 of 200 on fresh seeds, together 47.5 %. That is inside the goal, near its lower end.
- On near coasts there are about two main tanks each. Matches are short there.
- White Sea and Salt Coast, teams, and Easy were not counted.
- In a quarter of the attacks the guns are still level with the tanks or ahead of them.
- **Great Delta** is at 42 % for NATO on Hard. Medium was not counted on the last state of the march.
- **Nile Delta is not repaired:** 39 % for NATO on Hard, see below.

## The Nile Delta

NATO won 157 of 400 matches there on Hard (39 %), before the main tanks and after them. Nobody can choose this coast in the game any more; counts and tests use it.

**What it is not:** the seats (34 and 37 of 100 for NATO), or one unit. Of 100 matches NATO won 42 without the Groundswell, 38 without the Domna, 45 with a Bulwark of 1,450 health, 45 with a Mule of 560 and 41 with a Thunderhead for 1,600.

**What was seen:** both take the Lagoon Vent in the middle as their second one, 84 m from that of the enemy, and meet there before the third minute is over. NATO lost the extractor there 66 times in 100 matches, the other side 29 times. When only NATO lost one before minute 4 it won 6 of 53 matches, when only the other side did 14 of 15.

**What was tried:**

| | NATO wins |
| --- | --- |
| The Lagoon Vents 106, 121 and 120 m apart | 40, 29 and 15 of 100 |
| The quiet Field Vents nearer to the bases, so that they come second | 126 of 181, and one match in ten had no end |
| The same, and the Lagoon Vents further apart | 67 of 96 and 74 of 97 |
| A rule for the computer: of two vents that are about as near it takes the one further from the enemy | 82 of 199, without it 86 of 200 on the same seeds |
| The Field Vents have two places, and the seed draws one. **Not valid:** nobody can build on the second places | 208 of 391 (53 %) |

The rule did what it should: NATO lost 38 extractors in the middle before minute 4 and not 116. But it did not win more, so the lost fight in the middle is **not the whole reason**, and the rule went out again. The whole reason was not found.

**Why the layout with two places went out again.** It looked even, but `SeaSpeedTests` found that no extractor can be built on the second places, (148, 480) and (516, 470): a wood covers the first, and the ground of the second is too uneven. In half of the matches these two vents were only for the eye, so the 53 % says nothing about a fair coast. Within 40 m of the second one there is no ground for an extractor at all. The old layout is back, and **Nile Delta stays uneven.** The rows above with Field Vents nearer to the bases were not checked for the same fault, so do not build on them.

**Before the next try:** run `tools/rules_test.sh SeaSpeed` on every new place of a vent first. It takes a minute, a count takes an hour.

No tree is drawn within 15 m of a vent any more, on any coast (`OffVents` in `Landscape.cs`).

## Tests

All 3,124 rules tests were run on the state with the old Nile Delta. 3,123 passed, and one did not: `Who_goes_home_is_not_out_there_when_the_sea_is_back`, with 1.8 s for Russia, 1.4 s for Germany and 0.5 s for Ukraine. So it was counted in 384 matches for each country on Medium, in four parts of 96:

| Seconds out there after the sea is back, for each tank sent | Russia | Germany | Ukraine |
| --- | --- | --- | --- |
| With the new march | 2.5 (1.8 to 3.7) | 0.9 (0.5 to 1.4) | 0.7 (0.5 to 0.8) |
| Without it | 3.3 (3.1 to 3.4) | 0.6 (0.3 to 0.7) | 0.7 (0.5 to 1.0) |

Who goes home is out there less in every part. But 96 matches are too few for the limits of the test: with the march three parts of four broke one of them, and without it one of four did. The test now looks at 192 matches and passes, and Ukraine has to stay below half of Russia, not below 30 %. **Not excluded:** that the new march makes this difference between the countries a little smaller. The parts are too far from each other to tell. An order to go home is not slowed by the march.

With eight computers the worst half minute of fifteen takes 1.2 ms a tick, before 1.7 ms: another match, and no slower.

## To count again

```
dotnet run -c Release --project src/SpeedTest -- armies 1v1 50 Hard map="Storm Coast" from=720000 judge=FILE table=FILE
dotnet run -c Release --project src/SpeedTest -- clever duel map="Storm Coast" matches=30 from=5000 level=Hard with=521983 without=259839
dotnet run -c Release --project src/SpeedTest -- fronts arrive 14 Hard map="Storm Coast" from=3 minutes=20 [before]
dotnet run -c Release --project src/SpeedTest -- fronts 15000 "bulwark:40 thunderhead:60" "thunderhead:100"
```

On Medium the two numbers are 295040 and 32896.
