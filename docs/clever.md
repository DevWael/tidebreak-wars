# A computer that thinks

What was wanted stands in [next/clever.md](next/clever.md). First we looked at what the computer does stupidly, then we tried to repair it from the top. Almost everything here is for Hard and Admiral only. Easy and Medium got two things, an enemy each against a team and the end of a match that is won (Medium only), and all missions play exactly as before.

| What it does now | Since | What it is for |
| --- | --- | --- |
| It builds against what it has seen of you | 0.22 | strength |
| It answers what flies and what nobody of it can hit | 0.23 | strength on the large coasts |
| With unlimited money it places everything that is ready | 0.23 | strength with unlimited money |
| It strikes an army that has the water behind it | 0.23 | one sees that it thinks; as strong as before |
| A group that is losing goes home together | 0.23 | the same |
| A few show themselves elsewhere before its army comes | 0.23 | the same |
| On a large coast the armies of Hard gather before they attack a single enemy | 0.24 | matches end, and not by a rush |
| It sees that it has won, and then it does not wait any more ([middle-game.md](middle-game.md)) | 0.27 | a decided match ends sooner |
| Two friends of Easy and Medium take an enemy each; from Hard on they strike together ([below](#against-a-team-028)) | 0.28 | two against two is not lost by one alone |
| It places everything that is ready, with ordinary money too | 0.29 | strength on maps with more than two starts |
| It leaves a place alone for a while where an extractor fell before it had paid for itself | 0.30 | strength |
| Whoever has clearly won comes over the water too, and does not wait for dry ground ([jobs.md](jobs.md)) | 0.30 | matches end 2.5 minutes sooner |
| On a large coast a second gun later, of a type that it does not have ([jobs.md](jobs.md)) | 0.30 | one sees more of them; as strong as before |

Each one can be left out by itself (`Thought` in `src/Rules/Builder.Thoughts.cs`), and that is how it was measured: the same matches with and without.

## The twenty most stupid moments

From 50 matches of Admiral against Admiral on Wadden Sea (22), Nile Delta (18), Storm Coast (6) and Great Delta (4), looked at with `clever watch`. "Storm Coast 2, minute 33" is the match with seed 2. Roughly by what they cost: the first five are about whole armies, the last ones about single things. Matches against a person or a pilot were not watched.

| Nr. | What it did | Where one sees it | What became of it |
| --- | --- | --- | --- |
| 1 | Marched whole armies that cannot shoot upwards under aircraft: 23 Refractors and 17 Cuirassiers gone for next to nothing. In four matches on Storm Coast 37 % of all losses fell to something that they could not hit, about four fifths of that to Zeppelins, Hammerheads and Storm Gliders | Storm Coast 2, minute 33 | Repaired in 0.23 (Skies) |
| 2 | The same with one type only: 59 Thunderheads | Great Delta 3, minute 41 | The same |
| 3 | Fought on alone among enemies until nobody was left: 7 to 12 % of all losses | Nile Delta 60, minute 11 | Back in 0.23 (Lives) |
| 4 | Sent every guard at home against the first intruder, also those who cannot hit him | reading the code | Tried (Guards), and went out again |
| 5 | Had no power for a third of the match, and all its guns were silent | Storm Coast 5 and 6 | Tried (Lights), and went out again. In 0.29 a power plant no longer waits behind a building without ground (Places) |
| 6 | Lost 41,860 for 6,500, 9 Skyguards and 8 power plants among it, with an army standing near | Storm Coast 1, minute 32 | Not looked at by itself |
| 7 | Let others stand idle while 10 Mules beside them fell | Storm Coast 3, minute 26 | Not looked at by itself |
| 8 | Let a Lammergeier pick up its light vehicles one after the other and drop them: 85 in a match of four on Great Delta, 4 % of all losses. This list first said that the sea had caught 25 Thunderheads on the flats. That was wrong: the tool took vehicles hanging over water for stranded ones. The sea itself takes at most 0.1 % of all losses in seven matches on Great Delta, Salt Coast and Storm Coast | Great Delta 1, minute 28 | It counts among what flies (Skies) |
| 9 | Attacked twice in a row into the same defence: 24,800 lost for 6,080 | Nile Delta 29, minutes 16 and 18 | Weighing what waits there was tried, and went out again |
| 10 | Went for the nearest building and not for the one that hurts | reading the code | Tried in four ways, and went out again |
| 11 | Raided extractors, refineries and trucks only, never power | reading the code | Tried, and went out again: no result changed |
| 12 | Let engineers stand in the fire: helpers at home are 1 to 8 % of all losses | Nile Delta 22, minute 10: 7 Sappers | Tried, and went out again: it lost |
| 13 | Never drew the enemy away before it came | reading the code | Back in 0.23 (Feints) |
| 14 | Lost extractors far out: 4 to 10 % of all losses | Nile Delta 61, minute 15: 4 at once | Half of it repaired in 0.30 (Shuns) |
| 15 | Two Colossi alone among enemies, for 11,200 | Wadden Sea 9, minute 20 | Looked at again: who falls alone among enemies is 8 to 9 % of all losses. Two ways against it were counted before and brought nothing (nobody follows an army alone, do not attack what is stronger). Left as it is |
| 16 | 44 Fledglings and 5 Simurghs for 1,500 | Storm Coast 6, minute 37 | Mostly a mistake of the tool: Fledglings cost nothing, the Simurgh hatches new ones. It no longer counts them |
| 17 | 16 Wrens lost at one place within a minute | Wadden Sea 9, minute 18 | The same: Wrens belong to a carrier and cost nothing |
| 18 | Five Groundswells lost in the harbour for nothing | Storm Coast 5, minute 36 | A losing fleet that goes home together was tried in 0.30, and went out again. Ships that turned back settle in the harbour first now, and a submarine has one leader |
| 19 | 7,000 lying idle on average through the whole match | Storm Coast 4 | Repaired in 0.29 where a finished building blocked the others (Places) |
| 20 | Five trucks lost at one base | Great Delta 2, minute 53 | Looked at again: all trucks are 0.5 to 0.6 % of all losses on the large coasts. Left as it is |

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
- **The ten characters stay ten:** after ten minutes against Admiral a stranger names the right commander in 68 % of 200 matches, and in 72 % of the same matches before. The difference is within chance.
- **How much is right?** With 40 % instead of 15 % it won 52.5 % and 60.8 %, with 4 % 66.2 % and 58.3 %, with 15 % 65.8 % and 62.5 % in the same 120 matches each.
- **Not measured:** more than two sides, other speeds of the sea, survival, and whether a person finds it clever.

## What one sees: the water, the retreat, the feint

On these two maps they win neither more nor less, and that is enough: they are there because a person sees them. On Wadden Sea and Nile Delta, Admiral with all three against Admiral without any of them, 200 new matches each: **50.5 %** ± 2.5 and **51.5 %** ± 2.3. In a match of 20 minutes a computer springs a trap about once (0.9), turns round with a group three times and feints every second match, the bold ones about once.

**The water behind you.** For two minutes before tanks have to be off the flats it looks for an army of yours on its own side that has no dry way home. When it is clearly stronger there, everybody at home goes for that army. *Go home in time, or stay out of its reach.*

![](../design/shots/clever-trap.jpg)

*Americans in red have come over the flats at low water. The Egyptians strike them there, and then the sea closes the way.*

**The retreat.** It counts what both sides can do to each other within 75 m, and with less than about half the strength the whole group drives home at the same moment, is repaired, and comes again. A few who are apart fall back to the others instead, and who has more than 450 m to go home stays (since 0.24, see below). How early follows from the character: France below 55 %, Germany 50 %, the United States and Ukraine 45 %, most others 40 %. Russia never turns round. *Do not let it go: whoever follows gets it with its back turned.*

![](../design/shots/clever-retreat.jpg)

*Seventeen Germans under the kites of China. They leave the island together, and are half way home half a minute later.*

**The feint.** Before a larger attack its quickest go to another place of yours, and the army comes when they are about to be seen. Only the bold ones do it: not France and Germany, who are careful, and not Russia, who comes on one road. One time in four it leaves it out, the wait is another each time, and the few either fight there or run as soon as as many come for them. *Do not send everybody against two wagons.*

![](../design/shots/clever-feint.jpg)

*Two Egyptian wagons drive over the water and show themselves before the American base. The army lands somewhere else.*

## What flies

A third of all that was lost on the large coasts fell to Zeppelins, Hammerheads and Storm Gliders. The computer asked which unit is good for its money, and a tank is that also when ten airships are above it. Now it keeps an account for each kind of aircraft that it has seen: how much of it is there, and how much of that its own can answer. As long as much of it is open, whatever can hit it comes first: batteries, flak vehicles, fighters. Which these are follows from the guns alone (`src/Rules/Builder.Skies.cs`), and the aircraft are as strong as before.

| Admiral, with it against without it | |
| --- | --- |
| Storm Coast, 100 matches | **60.5 %** ± 3.5 |
| Storm Coast, 100 other matches, after the repairs | **59.5 %** ± 3.8 |
| Nile Delta, 200 matches | 49.8 % ± 1.0 |

## Unlimited money

Ten matches were looked at first. One mistake was larger than all others: **finished buildings waited for their ground.** The computer places one at a time and began to look in the middle of its base each time. In a full base that takes long, and everything behind it waits too. In one match five flak buildings stood against 120 attack aircraft, and four more were ready and waited.

| How long a finished building waits, on average | Without unlimited money | With it |
| --- | --- | --- |
| Easy | 10 to 13 s | 10 to 12 s |
| Medium | 6 to 18 s | 18 to 23 s |
| Admiral before | 3 to 16 s | 31 to 34 s |
| Admiral now | the same | **6 to 11 s** |

(Two or three matches each on Wadden Sea. So without unlimited money it is no fault worth a repair, and Medium was left as it is.)

Now it looks for ground for all of them at once and remembers where it has looked (`src/Rules/Builder.Hands.cs`). Every second battery stands in the middle of the base and not at its front, up to four are built at the same time, and power plants come first: with so many batteries the power was gone for up to 49 % of the time, and now it is hardly ever. After seven minutes 71 to 87 buildings stand and not 27 to 30.

| With unlimited money, Admiral with everything new against Admiral of 0.22, 48 matches each | |
| --- | --- |
| Wadden Sea | **75.0 %** ± 4.0 |
| Nile Delta | **81.2 %** ± 4.3 |
| Salt Coast, 2 against 2, 20 matches, a version before the last | 52.5 % ± 6.9: nothing shown |

**Walls** come as soon as the first guns stand (after about 100 seconds), and not after five minutes: by then the new batteries had filled the ground before them, and Admiral built walls in 1 of 12 matches. Now in 12 of 12 on Wadden Sea and on Nile Delta. The strength stayed: 81.2 % ± 4.5 and 79.2 % ± 6.8 in 24 matches each.

These matches were stopped after 14 minutes (12 on Salt Coast), and whoever owned three fifths of everything then had won. About half of them ended so on Wadden Sea, a third on Nile Delta, all on Salt Coast. Three sets of matches with earlier versions gave 77 to 79 %.

**Ticks**, eight Admirals with unlimited money, two seeds, six minutes, from minute 1.5 on: the longest one takes 14 ms, and 15 ms before. Only one is longer, 32 to 33 ms (before 33 to 34): the first time that somebody builds walls, once for each start of the program. The average is the same. An earlier version of this page spoke of 34 to 67 ms. That was the tool and not the game: it did not translate the program as the game does, and showed the translating.

## All of it together

Everything new against 0.22, in matches that chose nothing:

| | Wadden Sea | Nile Delta | Storm Coast |
| --- | --- | --- | --- |
| Admiral | 50.0 % ± 2.2 (200) | 51.5 % ± 2.2 (200) | 51.5 % ± 4.2 (100) |
| Hard | 47.0 % ± 2.6 (200) | 49.0 % ± 1.9 (200), a version before the last | not measured |

- **So with the usual money Admiral and Hard are as strong as in 0.22, not stronger.** Hard on Wadden Sea is at the lower edge: three sets of 200 with three versions gave 46.5 %, 49.0 % and 47.0 %.
- **On Storm Coast the tricks seem to cost what the answer to aircraft wins.** In the same 100 matches: the answer alone 59.5 % ± 3.8, everything without the retreat 56.0 % ± 4.2, everything 51.5 % ± 4.2. The differences are not much larger than chance. That the way home counts more now did not change it (52.0 % before). In 0.24 it was measured by itself: see below.
- **The levels stay in order:** Admiral beats the Hard of 0.22 in 95 % ± 2.8 (60 matches, Wadden Sea).
- **Not measured again:** how often the commanders are recognized, and which union wins. The balance of the countries is counted on this version.

## Large coasts with two players (0.24)

> **To be counted again.** On maps with more than two starts the match tool put two players on opposite places, 1,250 to 1,600 m apart. The game puts them on neighbouring ones, 480 to 610 m apart. The numbers of this section are for the long way.

**Matches that did not end.** Hard against Hard often stood undecided after an hour, although one side had twice the army of the other or more. He knew where to go, and the sea did not stop him. He believed that the beaten one was still three times as strong as what he had seen of him, left half of his army at home, and sent every few new units after the others: up to 525 attacks in one match, each of them too small. The rules for gathering (`src/Rules/Builder.Press.cs`) were there already, but only for more than two players or unlimited money. Hard now has them against a single enemy too, from the first attack on. Only the walking island is left out: with it Hard beat the island in its first low water.

**What a player notices:** the army stops on dry ground 200 to 350 m before your base until enough are there, and then all come together. What is left of an attack goes back there and comes with the next one. *Look for the place where it gathers, and strike there before it is full.*

Hard against Hard, the same matches with and without, powers and commander units on, undecided after 60 minutes:

| | Great Delta | Storm Coast | Salt Coast | Northern Fjords | Together |
| --- | --- | --- | --- | --- | --- |
| Before, 40 matches each | 9 | 5 | 8 | 5 | **27 of 160** |
| Now | 4 | 3 | 0 | 5 | **12 of 160** |

The matches also end earlier: in the last 24 of each after 33, 33, 29 and 36 minutes on average, and before after 35, 34, 38 and 42. On Northern Fjords as many as before stay open. In those that do, both sides usually still have an army.

Strength, those who gather against those who do not:

| | Great Delta | Salt Coast | Storm Coast | Northern Fjords |
| --- | --- | --- | --- | --- |
| Hard | 52.9 % ± 2.4 (280) | 56.1 % ± 2.2 (280) | 49.5 % ± 2.1 (280) | 50.6 % ± 2.4 (280) |
| Admiral | 58.1 % ± 5.2 (80) | 48.1 % ± 4.4 (80) | **42.5 % ± 2.3** (320) | not measured |

So Hard is a little stronger, or as strong. (80 of each 280 were played on a slightly earlier version.) Admiral loses with it on Storm Coast, in three sets of matches one after the other (43.8 %, 41.5 %, 42.0 %), so he does not gather against a single enemy. Of his matches 38 of 160 stay open after an hour (Great Delta 7, Storm Coast 16, Salt Coast 8, Northern Fjords 7, of 40 each).

**Why Admiral loses with it** was looked for by leaving out one rule at a time, on Storm Coast, 200 matches each (± 3). With all rules he won 41.8 % of the same matches:

| Left out | He wins |
| --- | --- |
| The place where they gather | 43.3 % |
| Hurt tanks stay when their side is winning | 43.3 % |
| At most six go raiding | 45.5 % |
| Waiting until more are together | 41.3 % |
| Slow units count for less when the enemy is far | 44.3 % |

No single one is the cause, so nothing was repaired. The first 100 matches had shown up to 48.5 % for two of them, and the next 100 took it back. Who gathers also loses a little more: 50 to 54 % of all losses are on his side.

**Does it use the front well?** On the large coasts it did not: half of the army was on the way while the first ones fought. Now it waits for them. On the small ones (Wadden Sea, Nile Delta) an attack sets off as one already, and only new units follow it by themselves. To let them follow only as a group was tried again in 800 matches and won 48.6 % ± 0.9, so it went out.

**The retreat on Storm Coast.** With it against without it, Admiral, 200 matches: 50.2 % ± 2.4, and 49.0 % ± 0.7 of all losses. It won nothing and saved hardly anything, because whoever goes home there is gone for minutes. So it is left out for ways of more than 450 m and stays on the small coasts, where one sees it. With that limit, Admiral, 200 new matches each: Storm Coast 52.0 % ± 2.7, Wadden Sea 52.5 % ± 2.3, Nile Delta 48.5 % ± 2.1, and nowhere more losses than without a retreat.

## Waiting for the sea out of the fire (0.26)

Players told it three times: tanks that wait at the shore for low water stand in the fire of guns that they cannot reach. Now everybody, player and computer, waits at the last dry place on his way that no known gun reaches, and leaves it so that he is at the water when it falls. Whoever comes under such guns while he waits, or on the way there, goes out of their reach once and comes back in time. It is for all orders that lead over the water, and the sign "waits for the sea" stands where they will really wait. Missions play as before (`src/Rules/World.Shelter.cs`).

**It does not cheat and tells nothing:** only guns count that the side sees or has seen, and what drives is forgotten after a minute. A gun that nobody has seen changes nothing.

24 tanks against three Thunderheads (they reach twice as far as a tank) that see them, at 149 places on Storm Coast, Salt Coast, Great Delta and Northern Fjords. The same places with and without:

| Of 3,576 tanks | Left when the way opens | At the goal four minutes later |
| --- | --- | --- |
| Guns known, before | 2,913 | 2,603 |
| Guns known, now | **3,324** | **3,051** |
| Guns not known at first, before | 2,889 | 2,574 |
| Guns not known at first, now | **3,135** | **2,823** |

- **Both parts count:** without going out of the fire it is 3,255 and 2,972 with known guns, and no better than before with unknown ones.
- **It is not better everywhere:** with known guns more arrived at 85 places and fewer at 16 (the rest as many), with unknown ones at 77 and 26.
- **What does not help:** when the guns reach over the whole dry land behind the shore they wait at the water as before.
- **It goes well with arriving together** ([arrive-together.md](arrive-together.md)): the same 149 places with the first ones slowing down on the last 400 m and without. With known guns waiting in shelter brings 3,031 instead of 2,589 to the goal, and 3,051 instead of 2,603 without slowing down. From one tank of ten to nine of ten at the goal it is 44 s and not 50 s.
- **It does not win matches:** Hard with it against Hard without it, 200 new matches each: Wadden Sea 49.0 % ± 1.6, Storm Coast 48.3 % ± 1.8, and both sides lose as much as each other (49.8 to 50.3 %). In a whole match few tanks wait at a shore before guns. It is there for the player who sees his tanks stand in the fire.

## Against a team (0.28)

An enemy whom an ally already fights counted 450 points more, for every level. So the two of a team held each other at the same player, the one who lives nearer: two people who played together saw it in both of their matches. Now (`Shares`, `Builder.Shares.cs`):

- **Easy and Medium** take an enemy each, until one of them is falling.
- **From Hard on** they still strike together, but only the first of them chooses, and with every tide he may like another one better.
- **A person as an ally** is helped as before, and missions are as they were.

Two against two, the usual match, 40 matches each, everybody with the same thoughts, until somebody is out:

| | Same enemy | Only one of two friends attacked | The nearer friend gets |
| --- | --- | --- | --- |
| Easy, Storm Coast | 100 → 10 % of the time | 40 → 0 matches | 100 → 55 % |
| Medium, Storm Coast | 100 → 24 % | 38 → 0 | not counted |
| Medium, Great Delta | 100 → 29 % | 39 → 0 | not counted |
| Hard, Storm Coast | 100 → 99 % | 40 → 9 | 99 → 77 % |
| Hard, Great Delta | 100 → 99 % | 39 → 13 | 99 → 78 % |

- **On Hard it costs nothing that could be measured:** a team with it won 47.9 % ± 2.2 of 240 matches against one without it (Storm Coast, Great Delta, Salt Coast). Admiral: 50.2 % ± 2.2 of 240 on the same coasts.
- **It does not end a decided match sooner:** on Medium 8.4 minutes without and 8.7 with it, 120 matches each.
- **The unions stay even:** NATO won 59 of 111 without and 65 of 114 with it, Medium, four large coasts.

## Placing everything that is ready, with ordinary money (0.29)

Hard and Admiral, on maps with more than two starts (`Places` 512). A computer placed one finished building at a time, and one that found no ground blocked all behind it for up to three minutes, a power plant too. Now it looks for the ground of all of them at once, and what has no ground is given up for two minutes.

- **It is stronger:** with it against without it, the usual match, new matches: Admiral on Storm Coast 71.2 % ± 7.5 of 40, Hard on Great Delta 63.7 % ± 6.1 of 40, together 67.5 % ± 4.8. Few matches: that it is stronger is sure, by how much is not.
- **Matches end as before.** Admiral against Admiral, both with the same thoughts, 40 matches each, open after 60 minutes: Storm Coast 2 with it and 3 without, Great Delta 2 and 2.
- **Why it waited so long:** in 0.27 four to ten times as many matches stayed open with it. That was counted with two players on opposite places, 1,250 to 1,600 m apart. The game puts them on neighbouring ones, 480 to 610 m apart, and there it does not happen.
- **It costs no time:** eight Admirals with ordinary money, 25 minutes: 99 % of all ticks under 5.6 ms with it and 6.6 ms without, and no new long ones.
- **Not counted:** maps with many players and teams, and how the ten countries stand with it.

## Extractors that never pay for themselves (0.30)

Hard and Admiral (`Shuns` 1024, `Builder.Vents.cs`). An extractor pays for itself in two minutes. Of the 90 that fall in a match of two Admirals on Storm Coast or Great Delta, 47 to 51 fell sooner, nearly all of them where one had fallen less than three minutes before: whoever shot the first one still stood there. Besides, one was ordered because some free place was safe, and then it was put on the nearest one, safe or not.

Now a place where one did not pay for itself is left alone for two minutes, and no place is taken where it knows of enemies. Whoever has no extractor at all takes what there is.

| | Storm Coast | Great Delta |
| --- | --- | --- |
| Fell before it had paid, a match (10 matches each, Admiral) | 47 before, 26 now | 51 before, 19 now |
| With it against without it, 120 new matches each | Admiral 57.5 % ± 2.6 | Hard 56.2 % ± 3.4 |

**What it costs:** Admiral against Admiral, both with it, 9 of 120 matches were still open after 60 minutes, and 2 of the same 120 without it (Storm Coast 6 of 80 and 2 of 80, Great Delta 3 of 40 and 0 of 40). They last one to three and a half minutes longer. The weaker side throws less away too, and holds out longer.

## Tried, and out again

120 matches or more for each number, on Wadden Sea and Nile Delta, Admiral, if nothing else is said.

| Idea | Result |
| --- | --- |
| **Guards:** only as many against an intruder as he needs | left out by itself: 45.5 % and 54.0 %, Hard 56.5 % and 50.5 % |
| **Answers:** what its whole army cannot hit counts for more, by whether it flies, swims or stands on the ground. Counted for each kind of aircraft it stays: see above | 48.8 % ± 2.2 |
| **Lights:** a power plant before everything else when power is short | 50.0 % and 50.8 %, Storm Coast 50.6 % ± 2.4 |
| Go for what the enemy misses most | 56.7 % and 46.7 %; in new matches the whole was as good or better without it |
| Engineers leave the fire | 46.7 % (Wadden Sea) |
| Raids on power plants | 50.0 % (Wadden Sea), no result changed |
| Do not attack what is stronger | 49.2 % and 45.0 % |
| Hurt units go home earlier | 47.5 % and 53.3 % |
| Attackers in a base shoot at factories first | 50.0 % and 50.0 % |
| Nobody follows an army alone | 46.7 % and 50.8 %; again in 0.24, 200 matches each: Admiral 53.0 % and 46.0 %, Hard 46.8 % and 48.5 % |
| Gather only when far ahead and late (0.24) | 11 of 64 matches undecided, with gathering from the start 5, without either 14 |
| **Cover:** who can hit aircraft comes to units under aircraft that they cannot hit (0.27). 25 to 28 % of what an Admiral loses on large coasts falls that way, mostly with nobody near who could help | 100 matches each: Storm Coast 54.5 % and in new matches 44.0 %, Great Delta 51.0 % |
| The same, and those under aircraft go to meet him | 100 matches each: Storm Coast 46.0 %, Great Delta 58.0 %. Not measured again |
| Do not come back at once after a lost attack | 47.5 % and 50.0 % |
| **Hauls:** a fleet that is losing goes back to its harbour together, as groups on land do (0.30) | 120 new matches each: Admiral, Storm Coast 50.0 % ± 2.0; Hard, Great Delta 50.4 % ± 2.4. It saved no ships: 50.1 and 50.3 % of all losses |
| **Early visits to somebody greedy:** until minute 12 a few quick ones go for the extractors of whoever has many of them and few troops | not needed: see below |
| Goes against a base with a quarter more than it has seen there; gathers as an Admiral too | were meant to end matches that stayed open with the far start places. With the right ones they end |

- **A lesson:** Guards won 60 % with one number, and 49 % and 51 % with the numbers on both sides of it. That was luck with the same 60 pairs of matches. So only new matches count.

**Greed does not pay as it is.** The greedy one built nothing that shoots before minute 8 and put everything into its income. The usual match on Storm Coast, with neighbours as in the game, 100 matches for each number, won by the other one:

| Against | Without visits | With visits |
| --- | --- | --- |
| Hard, greedy, no turrets either | 88.5 % ± 3.0 | 91.5 % ± 3.0 |
| Hard, greedy, turrets as usual | 86.0 % ± 3.2 | 89.5 % ± 3.2 |
| Medium, greedy, no turrets either | 75.0 % ± 4.1 | 77.5 % ± 3.8 |
| Hard as usual | | 47.0 % ± 4.1 |

The visits make a match against somebody greedy about two minutes shorter on Hard. That they win more is not shown. A person who is greedy in a cleverer way than this one was not measured.

## To measure again

```
dotnet run -c Release --project src/SpeedTest -- clever shore matches=40 map="Storm Coast"          tanks that wait for the sea before guns; with SHORE_ALONE=1 before it nobody slows down on the last part
dotnet run -c Release --project src/SpeedTest -- clever watch matches=10 story map="Storm Coast"          what they lose, why, and to whom
dotnet run -c Release --project src/SpeedTest -- clever duel with=-1 without=0 matches=100 from=5001 map="Nile Delta"    with all thoughts against none
dotnet run -c Release --project src/SpeedTest -- clever finish with=-1 matches=24 from=8101 level=Hard map="Great Delta"          how many end, and what the leader does
dotnet run -c Release --project src/SpeedTest -- clever stands with=255 matches=40 from=60001 map="Storm Coast"          why they do not end: what the weaker and the stronger side have, build and lose every five minutes
```

With `story` it also tells when and where a trick is played, for `tools/look.sh`: `countries=egypt,usa from=3` is the same match as `--teams=1v1 --countries=egypt,usa` there.

`with=` and `without=` are the numbers in `Thought`, added up. `minutes=14` ends a match earlier, for unlimited money. `level=`, `against=`, `teams=2v2` and `rich` work too. `matches=100` plays 200.
