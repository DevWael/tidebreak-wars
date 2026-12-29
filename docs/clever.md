# A computer that thinks

What was wanted stands in [next/clever.md](next/clever.md). First we looked at what the computer does stupidly, then we repaired from the top. Every repair is a *thought* that can be left out (`src/Rules/Builder.Thoughts.cs`), so each one could be measured against the same computer without it. Hard and Admiral have them. Easy, Medium and all missions play exactly as before.

## The twenty most stupid moments

From 50 matches of Admiral against Admiral on Wadden Sea (22), Nile Delta (18), Storm Coast (6) and Great Delta (4), looked at with `clever watch`. "Storm Coast 2, minute 33" is the match with seed 2. Roughly by what they cost: the first five are about whole armies, the last ones about single things. Matches against a person or a pilot were not watched.

| Nr. | What it did | Where one sees it | What became of it |
| --- | --- | --- | --- |
| 1 | Marched whole armies that cannot shoot upwards under aircraft: 23 Refractors and 17 Cuirassiers gone for next to nothing. In four matches on Storm Coast 37 % of all losses fell to something that they could not hit, about four fifths of that to Zeppelins, Hammerheads and Storm Gliders | Storm Coast 2, minute 33 | **Answers** |
| 2 | The same with one type only: 59 Thunderheads | Great Delta 3, minute 41 | **Answers** |
| 3 | Fought on alone among enemies until nobody was left: 7 to 12 % of all losses | Nile Delta 60, minute 11 | **Lives** |
| 4 | Sent every guard at home against the first intruder, also those who cannot hit him | reading the code | **Guards** |
| 5 | Had no power for a third of the match, and all its guns were silent | Storm Coast 5 and 6 | **Lights** |
| 6 | Lost 41,860 for 6,500, 9 Skyguards and 8 power plants among it, with an army standing near | Storm Coast 1, minute 32 | Not looked at by itself |
| 7 | Let others stand idle while 10 Mules beside them fell | Storm Coast 3, minute 26 | Not looked at by itself |
| 8 | Left 25 Thunderheads on the flats when the sea came: they were shot in the water, and 8 drowned | Great Delta 1, minute 28 | Open |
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

## The five thoughts

| Thought | What a player notices | Hard | Admiral |
| --- | --- | --- | --- |
| **Believes** | It builds against what it has seen of you. Send tanks twice, and the answer to tanks stands there. What it has not seen counts for 15 % of what it did before | – | yes |
| **Guards** | A small group at its base meets as many as it needs, and only those who can hit it. The rest stays for your army | yes | yes |
| **Lives** | A group that has less than 45 % of your strength there turns round, all at once, is repaired and comes back | yes | yes |
| **Answers** | When its army can hit nothing in the sky or on the sea, the next units can | yes | yes |
| **Lights** | A base without power builds a power plant before anything else | yes | yes |

Nobody gets anything that a person does not have. All of it works with what the side has seen.

## What it is worth

One against one, each match played twice with the sides changed. The ± is the standard error. These matches chose none of the numbers.

| | Wadden Sea | Nile Delta |
| --- | --- | --- |
| Admiral against the Admiral of before, 200 each | **60.0 %** ± 3.1 | **64.0 %** ± 2.8 |
| Only with Believes, 200 each | 59.5 % ± 3.2 | 58.5 % ± 3.0 |
| Hard against the Hard of before, 200 each | 56.5 % ± 3.1 | 57.0 % ± 2.7 |

- Admiral beats Hard in 95 of 100, Hard beats Medium in 100 of 100 (Wadden Sea).
- **Storm Coast:** Admiral 56.2 % ± 3.8 in 48 matches. 43 of them were not over after 32 minutes and were given to whoever owned three fifths of everything.
- **Easy, Medium and missions** have none of the five. Three matches each of Easy and Medium on Wadden Sea and Storm Coast were the same as before.
- **A tick** with eight Admirals, unlimited money and up to 1,500 units: 8.1 ms on average in the worst half minute, 7.8 before. Single ticks of more than 100 ms are there with and without the thoughts: the clean-up of memory in the match tool. When it cleans up in small pieces the slowest tick after the first half minute has 37 ms. One match.

**Not proven:** unlimited money (50 % ± 11 in 24 matches), 2 against 2 (58 % ± 7 in 24), more than two sides, other speeds of the sea, and whether a person finds it clever. Lives, Guards, Answers and Lights were chosen with few matches each, and what each of them brings by itself is not certain.

## Tried, and out again

| Idea | Result |
| --- | --- |
| Go for what the enemy misses most | first 56.7 %, but with new matches the same computer was as good or better without it |
| A feint before the attack | 49.6 % and 54.2 %; left out of the whole, nothing got worse |
| Engineers leave the fire | 46.7 % ± 2.0 |
| Raids on power plants | no result changed |
| Do not attack what is stronger | 49.2 % and 45.0 % |
| Hurt units go home earlier | 47.5 % and 53.3 % |
| Attackers in a base shoot at factories first | 50 % |
| Nobody follows an army alone | 46.7 % and 50.8 % |
| Do not come back at once after a lost attack | 47.5 % and 50.0 % |

**A lesson:** Guards won 60 % with one number, and 49 % and 51 % with the numbers on both sides of it. That is luck with the same 60 matches, and only new ones show it. Believes grew step by step, and new matches said the same.

## To measure again

```
dotnet run -c Release --project src/SpeedTest -- clever watch matches=10 story map="Storm Coast"          what they lose, why, and to whom
dotnet run -c Release --project src/SpeedTest -- clever duel with=-1 without=0 matches=100 from=5001 map="Nile Delta"    with all thoughts against none
```

`with=` and `without=` add up the numbers in `Thought`: 1 Answers, 2 Lives, 4 Believes, 8 Guards, 64 Lights. `level=`, `against=`, `teams=2v2` and `rich` work too. `matches=100` plays 200.
