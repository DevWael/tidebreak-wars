# A computer that thinks

What was wanted stands in [next/clever.md](next/clever.md). First we looked at what the computer does stupidly, then we tried to repair it from the top. Fourteen ideas were built and measured in about 14,000 matches. **One of them stays: Hard and Admiral build against what they have seen of you.** All others brought nothing that new matches confirmed. Easy, Medium and all missions play exactly as before.

## The twenty most stupid moments

From 50 matches of Admiral against Admiral on Wadden Sea (22), Nile Delta (18), Storm Coast (6) and Great Delta (4), looked at with `clever watch`. "Storm Coast 2, minute 33" is the match with seed 2. Roughly by what they cost: the first five are about whole armies, the last ones about single things. Matches against a person or a pilot were not watched.

| Nr. | What it did | Where one sees it | What became of it |
| --- | --- | --- | --- |
| 1 | Marched whole armies that cannot shoot upwards under aircraft: 23 Refractors and 17 Cuirassiers gone for next to nothing. In four matches on Storm Coast 37 % of all losses fell to something that they could not hit, about four fifths of that to Zeppelins, Hammerheads and Storm Gliders | Storm Coast 2, minute 33 | Tried (Answers), and went out again |
| 2 | The same with one type only: 59 Thunderheads | Great Delta 3, minute 41 | The same |
| 3 | Fought on alone among enemies until nobody was left: 7 to 12 % of all losses | Nile Delta 60, minute 11 | Tried (Lives), and went out again |
| 4 | Sent every guard at home against the first intruder, also those who cannot hit him | reading the code | Tried (Guards), and went out again |
| 5 | Had no power for a third of the match, and all its guns were silent | Storm Coast 5 and 6 | Tried (Lights), and went out again |
| 6 | Lost 41,860 for 6,500, 9 Skyguards and 8 power plants among it, with an army standing near | Storm Coast 1, minute 32 | Not looked at by itself |
| 7 | Let others stand idle while 10 Mules beside them fell | Storm Coast 3, minute 26 | Not looked at by itself |
| 8 | Let a Lammergeier pick up its light vehicles one after the other and drop them: 85 in a match of four on Great Delta, 4 % of all losses. This list first said that the sea had caught 25 Thunderheads on the flats. That was wrong: the tool took vehicles hanging over water for stranded ones. The sea itself takes at most 0.1 % of all losses in seven matches on Great Delta, Salt Coast and Storm Coast | Great Delta 1, minute 28 | Open |
| 9 | Attacked twice in a row into the same defence: 24,800 lost for 6,080 | Nile Delta 29, minutes 16 and 18 | Weighing what waits there was tried, and went out again |
| 10 | Went for the nearest building and not for the one that hurts | reading the code | Tried in four ways, and went out again |
| 11 | Raided extractors, refineries and trucks only, never power | reading the code | Tried, and went out again: no result changed |
| 12 | Let engineers stand in the fire: helpers at home are 1 to 8 % of all losses | Nile Delta 22, minute 10: 7 Sappers | Tried, and went out again: it lost |
| 13 | Never drew the enemy away before it came | reading the code | A feint was tried in two ways, and went out again: no gain |
| 14 | Lost extractors far out: 4 to 10 % of all losses | Nile Delta 61, minute 15: 4 at once | Open |
| 15 | Two Colossi alone among enemies, for 11,200 | Wadden Sea 9, minute 20 | Open |
| 16 | 44 Fledglings and 5 Simurghs for 1,500 | Storm Coast 6, minute 37 | Open |
| 17 | 16 Wrens lost at one place within a minute | Wadden Sea 9, minute 18 | Open |
| 18 | Five Groundswells lost in the harbour for nothing | Storm Coast 5, minute 36 | Open |
| 19 | 7,000 lying idle on average through the whole match | Storm Coast 4 | Open |
| 20 | Five trucks lost at one base | Great Delta 2, minute 53 | Open |

## It builds against what it has seen

For each unit that it could make, the computer asks how good it is against everything it expects. It expects what it has seen, and besides that a little of every type that the enemy could have. That little was about half of the whole. So it built a little against everything, and too little against what stood before it. For Hard and Admiral what nobody has seen counts for 15 % of that now (`Imagined` in `src/Rules/Builder.Thoughts.cs`).

**What a player notices:** send the same thing twice, and the answer to it stands there. Change what you build, and the answer is wrong for a while. It knows only what its side has seen, so whoever hides his army or shoots down its scouts is answered late.

| Minute 8: the flats are dry, and the armies go | Minute 10: the other one is at the door |
| --- | --- |
| ![](../design/shots/clever-meets.jpg) | ![](../design/shots/clever-at-the-door.jpg) |

*A match of two Hard computers on Wadden Sea, seen from one of them. What it chooses to build does not show in one picture: the numbers say that.*

One against one, each match played twice with the sides changed, 200 matches for each number. The ± is the standard error. These matches chose nothing.

| | Wadden Sea | Nile Delta |
| --- | --- | --- |
| Admiral against the Admiral of before | **58.2 %** ± 3.2 | **62.0 %** ± 3.1 |
| The same, other matches | 59.5 % ± 3.2 | 58.5 % ± 3.0 |
| Hard against the Hard of before | **54.0 %** ± 2.8 | **58.8 %** ± 3.0 |

- **The levels stay in order** (Wadden Sea, 100 each): Admiral beats Hard in 95, Hard beats Medium in 100.
- **No gain on the big coast and in teams:** Storm Coast 49.4 % ± 3.5 (80 matches, 75 of them not over after 32 minutes and given to whoever owned three fifths of everything), 2 against 2 on Salt Coast 48.8 % ± 5.3 (40).
- **Unlimited money:** 47.9 % ± 5.4 in 48 matches, so no gain there.
- **The ten characters stay ten:** after ten minutes against Admiral a stranger names the right commander in 68 % of 200 matches, and in 72 % of the same matches before. The difference is within chance.
- **How much is right?** With 40 % instead of 15 % it won 52.5 % and 60.8 %, with 4 % 66.2 % and 58.3 %, with 15 % 65.8 % and 62.5 % in the same 120 matches each.
- **Not measured:** more than two sides, other speeds of the sea, survival, and whether a person finds it clever.

## Tried, and out again

120 matches or more for each number, on Wadden Sea and Nile Delta, Admiral, if nothing else is said.

| Idea | Result |
| --- | --- |
| **Lives:** a group that is losing its fight goes home together | left out by itself: 52.5 % and 49.5 %, Hard 53.0 % and 49.5 % |
| **Guards:** only as many against an intruder as he needs | left out by itself: 45.5 % and 54.0 %, Hard 56.5 % and 50.5 % |
| Both of them against neither, 1,200 matches | 51.0 % ± 1.2 |
| **Answers:** what its whole army cannot hit counts for more | Storm Coast 54.2 % and 55.0 % at first; beside the thought that stays 48.8 % ± 2.2 |
| **Lights:** a power plant before everything else when power is short | 50.0 % and 50.8 %, Storm Coast 50.6 % ± 2.4 |
| Go for what the enemy misses most | 56.7 % and 46.7 %; in new matches the whole was as good or better without it |
| A feint before the attack | 49.6 % and 54.2 %; nothing got worse without it |
| Engineers leave the fire | 46.7 % (Wadden Sea) |
| Raids on power plants | 50.0 % (Wadden Sea), no result changed |
| Do not attack what is stronger | 49.2 % and 45.0 % |
| Hurt units go home earlier | 47.5 % and 53.3 % |
| Attackers in a base shoot at factories first | 50.0 % and 50.0 % |
| Nobody follows an army alone | 46.7 % and 50.8 % |
| Do not come back at once after a lost attack | 47.5 % and 50.0 % |

- **Lives and Guards** are what one would like to see most. The repaired version is in commit 98870b9d. A computer does not feint and does not chase as a person does, so against a person they may be worth more than against itself. Nobody has tried.
- **A lesson:** Guards won 60 % with one number, and 49 % and 51 % with the numbers on both sides of it. That was luck with the same 60 pairs of matches. What stayed was as good in three sets of new ones.

## To measure again

```
dotnet run -c Release --project src/SpeedTest -- clever watch matches=10 story map="Storm Coast"          what they lose, why, and to whom
dotnet run -c Release --project src/SpeedTest -- clever duel with=-1 without=0 matches=100 from=5001 map="Nile Delta"    with all thoughts against none
```

`with=` and `without=` are the numbers in `Thought`. `level=`, `against=`, `teams=2v2` and `rich` work too. `matches=100` plays 200.
