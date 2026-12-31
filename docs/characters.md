# The characters of the commanders

Each of the ten enemy commanders fights in a way of their own. A player should know after some minutes who is on the other side, without reading a name, and find out how to use that. What was wanted stands in [next/characters.md](next/characters.md).

## The ten

| Who | How they fight | How you use it |
| --- | --- | --- |
| **Loretta Tarbrook**, United States | Looks first, strikes second. Twice as many drones as others, and much from the air, although her airfield comes late. On Easy she does not wait for the drones | Shoot the drones down. Each new one comes later, and she waits up to 90 seconds or attacks blind |
| **Solène Courvallon**, France | Keeps her distance. A little more for long guns, takes what stands in front long before she tries the heart of a base, and goes home early | She gives way. Hold the outer places, and come near quickly: long guns are helpless against what is close |
| **Henning Brinkwerth**, Germany | A quarter of his army is heavy tanks. Hurt ones drive home to be repaired, and the others turn back before the sea closes the way, unless they are winning | Half of all that he sends drives home hurt. Cut them off there, or follow them |
| **Sarmad Tanoli**, Pakistan | In no hurry. More vents than others, and he lets the first low water pass, only not on Hard | The first low water is yours. Every quiet minute pays him |
| **Nazar Stepovenko**, Ukraine | Light and quick. Sends more than twice as many vehicles as others, raids at every water, and is gone after 40 seconds, unless he is winning | He does not stay. Hold out for 40 seconds, or hit his base while he is away |
| **Gleb Zalivnov**, Russia | Everybody together on one road, straight at the heart of the base, with longer guns than others. No raids, no second front, and he hardly turns round | Your vents are safe from him, so take more of them. And raid his |
| **Qiao Ruolan**, China | Masses of soldiers, two fifths of all that she builds. The first attack is early, and each one is larger than the last | Whatever hits many soldiers at once. Strike right after a wave has broken |
| **Hatem Elgisrawy**, Egypt | Moves when the water moves. His tanks set off while the sea still leaves, his ships already while it comes | When the sea stands low, no new tanks set off. That is your time |
| **Ryu Hae-sol**, North Korea | Comes with the rising water: ships and hovercraft, and landings twice as often as others. Tanks come at low water like those of others | Guard the shore when the water rises |
| **Golnar Karvandi**, Iran | Many small stings at once: raids on several vents, attacks in up to three groups, and from Hard on drones over everything | Each one is small, and her army is never together. A guard at every vent, and one strong army at her base |

One sentence for each, as a measure: whoever has played ten minutes against one of them should be able to say it. It is not shown in the game, because a character is better discovered than read. *Looks first. Keeps her distance. Comes with heavy tanks and takes them home. In no hurry. Never stays long. Never turns round. Comes on foot, and more each time. Moves when the sea moves. Comes with the rising sea. Comes from all sides.*

## How it works

- **A row of numbers for each country:** `data/game/characters.csv`; `src/Rules/Character.cs` says what each column means. 100 is what everybody does.
- **A row can count for one level only** (`level`). The same habit is not worth the same to everybody: early drones and an early airfield ruin an Easy computer, raids are strong on Hard, and on Admiral most of all. Seventeen of the forty have such a row. Mostly only the dose changes. Two habits change with it: on Easy the United States do not wait for drones and have no more than others, and on Hard and Admiral Iran raids in threes and not alone. On Admiral Ukraine likes light vehicles less than others, because there his habits alone make him strong enough.
- **They only lean what the computer thinks anyway** (`src/Rules/Builder.Character.cs`). No line asks for a country or for a type: tastes go by what a type *is* (heavy, light, on foot, a ship, floating, flying, shooting far), so a new unit needs nothing here. The answer to what the enemy builds counts as before.
- **Nobody locks themselves in.** Who wants to look first waits 90 seconds at most. Who lets a low water pass does so for 14 minutes at most. After a low water without an attack everybody dares more, as before. With money without end nobody waits for the water or for an hour.
- **Missions keep their own plans:** no characters, and the Admiral of a mission keeps 12 guards as before, because the missions were weighed that way. A computer without a country has no character either. Two things changed for everybody all the same, and not in missions: the guards of the Admiral, and what happens when scouts are shot down. Both are below.
- **Saved matches** hold what is needed: the group in a split attack, what was looked at, where a raid was just now.

**The lines of the commanders stay as they are.** The game says a greeting, a victory and a defeat, and each country has exactly one of each. They were written from the same tempers and fit. There is nothing to choose.

## Fair comes before clear

The aim: each country wins within 5 points of what it won without a character, all ten together within 2. What each lean costs was measured first: 19 of them, each for all ten countries, 400 matches each on Wadden Sea and Nile Delta, Medium. On other levels some are worth something else: see below.

| Costs or brings nearly nothing (within 4 points) | Makes stronger | Makes weaker |
| --- | --- | --- |
| Which water one moves with, how many groups, where to, when to go home, ships, landings | Light vehicles +16, long guns +10, aircraft and hovercraft +4 to +6 | One more gun at the start −10, heavy vehicles −5, looking first −4 |

So the habits are made of the first column, and the tastes are small. Where a taste is strong (tanks of Germany, soldiers of China) it is what one sees most.

**What was tried and left out:**

- Germany waits until its whole army is repaired: 7 points weaker.
- A second factory or an early gun: 10 to 24 points weaker.
- A larger first army for Russia and Pakistan: it stands in the table and does nothing that one could measure. In the first ten minutes the money makes the army, not the wish. So Pakistan lets a low water pass instead.
- Very heavy tanks for Russia: 7 to 15 points weaker.

## The measurements

December 28 and 29, 2026. Duels on Wadden Sea and Nile Delta, each match played twice, with the character and without, against a computer without one. No match counts here that chose a number.

**Is it fair?** How many points more or less each of them wins:

| | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| China | −3.0 ± 2.5 (480) | **−5.9** ± 4.1 (230) | −4.6 ± 3.9 (240) | +0.4 ± 3.8 (240) |
| Egypt | −1.5 ± 3.1 (240) | +1.7 ± 2.8 (230) | +1.2 ± 3.4 (240) | +1.1 ± 1.8 (480) |
| France | +3.2 ± 2.1 (480) | +2.6 ± 2.3 (400) | +2.1 ± 1.9 (560) | +2.7 ± 3.1 (240) |
| Germany | −3.1 ± 3.1 (240) | −1.0 ± 2.7 (240) | +0.4 ± 3.0 (240) | −4.6 ± 3.5 (240) |
| Iran | −4.0 ± 3.8 (240) | −5.0 ± 3.6 (240) | **+11.5** ± 4.3 (240) | +2.9 ± 3.7 (240) |
| North Korea | +4.9 ± 2.1 (560) | +2.8 ± 3.0 (230) | −0.4 ± 2.7 (240) | −4.4 ± 3.0 (240) |
| Pakistan | **+5.4** ± 3.4 (240) | +0.4 ± 3.2 (230) | −1.5 ± 3.4 (240) | +0.0 ± 2.1 (560) |
| Russia | −1.0 ± 3.3 (240) | +3.8 ± 2.9 (240) | +1.9 ± 3.5 (240) | +2.7 ± 3.3 (240) |
| Ukraine | −4.4 ± 2.4 (480) | −0.2 ± 2.9 (230) | +0.4 ± 2.9 (240) | −3.1 ± 3.1 (400) |
| United States | +0.0 ± 2.9 (240) | −1.0 ± 4.2 (240) | −1.9 ± 3.8 (240) | +4.0 ± 4.1 (240) |
| **All ten** | **−0.3** ± 0.9 | **−0.2** ± 1.0 | **+0.9** ± 1.1 | **+0.2** ± 1.0 |

- **All ten together are within 1 point on every level, and 37 of 40 are within 5.** In brackets: the matches behind each number, 230 at least. The ± is the standard error, and twice that is still possible. So for a single country "within 5" is likely and not certain, and "within 3", as first asked for, is not proven.
- **One is clearly outside: Iran on Hard, +11.5.** With `light` 94 instead of 98 in that row it is +3.0 ± 3.4 in 320 new matches. The balance of the countries decides about it. China on Medium and Pakistan on Easy are just outside; for China 320 trial matches with the same row, which are not in the table, said +6.4.
- The six whose own rules did not change count with all matches that were played with the row of today, also from before the scouts changed for everybody.
- **A lesson:** the first table was fair on Medium and over all levels together, and still the United States won 32 points less on Easy and Iran 17 more on Hard. Averages hide this. And of six numbers that trials had chosen, two did not hold in new matches. Choose with some matches, prove with others.

**Changed since, on December 29, 2026,** for the balance on Medium: the United States (airfield later, one drone fewer, less from the air), France (long guns), Pakistan (its third extractor one place later), Iran (one drone fewer, no raids at low water; on Hard fewer light vehicles). The rows for these four above and the shares below were measured before that. After it, 30 matches each on Wadden Sea, Medium, after ten minutes: scouts of the United States 1.7 without and 3.2 with the character, of Iran 2.9 and 3.0. Iran on Hard: +3.0 ± 3.4 in 320 matches that did not choose the number.

**Changed again, on December 30, 2026,** for the balance on Medium and Hard: the United States build their airfield later than others and no longer earlier (Medium, Hard and Admiral), Germany likes heavy tanks a little less, Ukraine likes light vehicles more on Medium, and on Hard no more than others; there Ukraine also raids like others and no longer more often, Russia likes long guns less, North Korea likes hovercraft less, and Pakistan on Hard no longer lets the first low water pass and comes with an army of usual size, because with the long wait it won 73% on the big maps and without it 61%. Germany and North Korea have no row of their own for Easy, so theirs counts there too. Ukraine got one: with her stronger Wagon Fort and Wind Rider she won 77% on Easy and 62% on Admiral, on the small maps. Now she likes light vehicles less on both, lets the first low water pass on Easy, and wins 51% and 53% (150 new matches each). No table on this page was measured again.

**And on December 31, 2026,** for 0.28: Ukraine on Hard likes long guns more, light vehicles and soldiers a little less, and lets the first low water pass with the large attack. North Korea on Hard likes light vehicles more. Pakistan on Medium comes with a smaller army and no longer lets the first low water pass.

**And for 0.30:** Ukraine has a row for Medium of its own: a larger army before the attack, more of it at home, fewer light vehicles and soldiers. Her Wagon Fort now needs the Radar Uplink and lasts longer, and with that alone she won too often on Medium on the big maps.

**Can one tell them apart?** A stranger who sees only what was built and when, where and with what they attacked names the right one of ten after ten minutes (luck: 10 %):

| | without | with |
| --- | --- | --- |
| Medium | 49 % | 63 % |
| Easy | 44 % | 57 % |
| Admiral | 44 % | 67 % |

Without a character it is their own units that give them away. The United States are named *less* often than before (Medium: 73 % to 58 %): many drones and aircraft make them look like Iran. This one is the weakest of the ten.

**What they do in the first ten minutes,** Medium, without and with: heavy tanks of Germany 9 % to 26 % of the army; soldiers of China 28 % to 40 %; scouts of the United States 1.9 to 5.3 and of Iran 3.2 to 6.3; aircraft of the United States 4 % to 14 %; long guns of Russia 11 % to 19 %; attacks of Egypt while the water falls 26 % to 34 %; attacks of Iran while it rises 19 % to 31 %. Iran is in three or more places at once for 69 seconds of a match, China for 14 (12 matches each, on the rules of now; the other numbers are from the day before).

**Money without end:** all ten together +2.1 ± 4.7 (Wadden Sea, Medium, 14 matches for each country). What a single country gains is not known. What they build still differs (heavy tanks of Germany 14 % to 31 %, soldiers of China 13 % to 22 %, scouts of the United States 3 to 15); when and where they attack hardly does.

**The war for the coast:** each enemy there has his character. In 40 battles they built as they should. Whether it is fair there was not measured.

**What the ten do that others do not,** 24 matches each: of every tank that Russia sends one finds 3.5 seconds out there in the first 20 after the sea is back, of Germany 1.4 and of Ukraine 0.2. Iran is in three or more places in 15 % of the time that anybody of hers is out, the others in 3 to 10 %. **What does not show:** Ukraine attacks in two places at once in the table, but is not in two places more often than others.

**Allies** still come when somebody calls: 66 of 74 calls were followed, 56 of 69 without characters.

**The time of a tick** with eight Hard computers: 1.07 ms on average, 1.00 without, in three matches of 25 minutes. The worst ticks are the same.

**Without a character** the same matches on Medium ended with the same fingerprint as before, until the scouts changed for everybody.

**A habit is no gift.** On Admiral a computer that uses the weakness of each commander wins 54 % and not 49 % (+4.4 ± 1.9, 80 matches for each country, before the last repairs). Russia is the most open: 45 % to 74 %, by raids and more vents. China follows, 41 % to 54 %. For North Korea one more gun and ships were the wrong answer: 39 % to 22 %. A person can do better than these simple answers.

**Not measured:** the 2 km maps with characters (one match takes a processor 100 seconds), and seas of another speed.

## The Admiral keeps fewer guards

Found on the way. The strongest computer wanted 12 guards for each extractor before it built the next, Hard only 4. With 6 it has one extractor more after ten minutes. All ten countries, without characters, against the Admiral of before:

| | 12, as before | 8 | **6** | 5 |
| --- | --- | --- | --- | --- |
| Duels, two times 200 | 47 %, 50 % | 66 %, 70 % | **70 %, 72 %** | 67 %, 76 % |
| Against small raids at every water, 160 | 45 % | 57 % | **71 %** | |
| Extractors lost in a match, and left at its end (raids) | 2.5, 2.1 | 3.0, 2.7 | 3.1, 3.4 | |

On Storm Coast it makes nearly no difference: 58 % and not 54 % of 12 duels, and all 8 matches of two against two ended the same.

## Shooting down the scouts won the match

Found while asking whether a habit is a gift. Whoever shot down every scout that came near had nearly won, against every computer: it spent all that it earned on new ones, 38 of them in a match on Admiral. Now the next one waits 30 seconds after the first loss, a minute after the second, up to two and a half. Not on Easy, and not in missions. 48 duels each, NATO against Russia:

| Scouts shot near the enemy | before | now | nobody shoots them |
| --- | --- | --- | --- |
| Medium | 11 won | 14 | 13 |
| Hard | 11 won | 16 | 25 |
| Admiral | 4 won | 18 | 17 |

**The levels are in order,** 200 duels each, before both changes and now: Admiral beats Hard in 159 and now 191, Hard beats Medium in 198 and 198, Medium beats Easy in 173 and 174.

## To measure again

```
dotnet run -c Release --project src/SpeedTest -- characters 20 Medium until=6,10,60 to=a.csv map="Wadden Sea"    the same matches with and without characters
python3 tools/characters.py wins a.csv         who wins how often, with and without
python3 tools/characters.py traits 10 a.csv    what each of them did in the first ten minutes
python3 tools/characters.py tell 10 a.csv      how often a stranger names the commander from that
dotnet run -c Release --project src/SpeedTest -- characters 10 Medium half=with minutes=18 paths=ways to=b.csv map="Wadden Sea"
python3 tools/paths.py ways.jpg ways           the ways of everybody, a map for each commander
```

`table=FILE` tries another table, `counters=FILE` lets the enemy of each commander fight as that file says: somebody who knows the habit and uses it. `war` takes battles of the war for the coast. Look at each level by itself. `characters=none` turns them off in every other mode of the tool.
