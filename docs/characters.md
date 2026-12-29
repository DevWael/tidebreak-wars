# The characters of the commanders

Each of the ten enemy commanders fights in a way of their own. A player should know after some minutes who is on the other side, without reading a name, and find out how to use that. What was wanted stands in [next/characters.md](next/characters.md).

## The ten

| Who | How they fight | How you use it |
| --- | --- | --- |
| **Loretta Tarbrook**, United States | Looks first, strikes second. Three times as many drones as others, an early airfield, much from the air | She does not attack a place that her drones have not seen. Shoot them down, and the attack comes later |
| **Solène Courvallon**, France | Keeps her distance. Long guns, takes what stands in front long before she tries the heart of a base, and goes home early | She gives way. Hold the outer places, and come near quickly: long guns are helpless against what is close |
| **Henning Brinkwerth**, Germany | Three times as many heavy tanks as others. Hurt ones go home to be repaired, and when the sea comes back all do | When the water rises, follow him home |
| **Sarmad Tanoli**, Pakistan | In no hurry. More vents than others, and he lets the first low water pass | The first low water is yours. Every quiet minute pays him |
| **Nazar Stepovenko**, Ukraine | Light and fast. Attacks in two places at once, raids at every water, and is gone after 40 seconds | He never stays. Hold out for 40 seconds, or hit his base while he is away |
| **Gleb Zalivnov**, Russia | Everybody together on one road, straight at the heart of the base. No raids, no second front, and he does not turn round | Your vents are safe from him. Mines and guns on the one road, and your own army round the back |
| **Qiao Ruolan**, China | Masses of soldiers, half of all that she builds. The first attack is early, and each one is larger than the last | Whatever hits many soldiers at once. Strike right after a wave has broken |
| **Hatem Elgisrawy**, Egypt | Moves when the water moves. His tanks set off while the sea still leaves, his ships while it comes | When the sea stands, high or low, he begins nothing. That is your time |
| **Ryu Hae-sol**, North Korea | Comes with the rising water: ships, hovercraft, and landings twice as often as others | Guard the shore when the water rises, attack at low water |
| **Golnar Karvandi**, Iran | Many small stings at once: single raiders at several vents, attacks in up to three groups, drones over everything | Each one is small, and her army is never together. A guard at every vent, and one strong army at her base |

One sentence for each, as a measure: whoever has played ten minutes against one of them should be able to say it. It is not shown in the game, because a character is better discovered than read. *Looks first. Keeps her distance. Goes home with the sea. In no hurry. Never stays long. Never turns round. Comes on foot, and more each time. Moves when the sea moves. Comes with the rising sea. Comes from all sides.*

## How it works

- **A row of numbers for each country:** `data/game/characters.csv`; `src/Rules/Character.cs` says what each column means. 100 is what everybody does.
- **They only lean what the computer thinks anyway** (`src/Rules/Builder.Character.cs`). No line asks for a country or for a type: tastes go by what a type *is* (heavy, light, on foot, a ship, floating, flying, shooting far), so a new unit needs nothing here. The answer to what the enemy builds counts as before.
- **Nobody locks themselves in.** Who wants to look first waits 90 seconds at most. Who lets a low water pass does so for 14 minutes at most. After a low water without an attack everybody dares more, as before. With money without end nobody waits for the water or for an hour.
- **Missions keep their own plans,** and a computer without a country fights as before, to the last number.
- **Saved matches** hold what is needed: the group in a split attack, what was looked at, where a raid was just now.

**The lines of the commanders stay as they are.** The game says a greeting, a victory and a defeat, and each country has exactly one of each. They were written from the same tempers and fit. There is nothing to choose.

## Fair comes before clear

Each country wins within 5 points of what it won without a character, all ten together within 2. What each lean costs was measured first: 19 of them, each for all ten countries, 400 matches each on Wadden Sea and Nile Delta, Medium.

| Costs or brings nearly nothing (within 4 points) | Makes stronger | Makes weaker |
| --- | --- | --- |
| Which water one moves with, how many groups, where to, when to go home, ships, landings | Light vehicles +16, long guns +10, aircraft and hovercraft +4 to +6 | One more gun at the start −10, heavy vehicles −5, looking first −4 |

So the habits are made of the first column, and the tastes are small. Where a taste is strong (tanks of Germany, soldiers of China) it is what one sees most.

**What was tried and left out:**

- Germany waits until its whole army is repaired: 7 points weaker.
- A second factory or an early gun: 10 to 24 points weaker.
- A larger first army for Russia and Pakistan: no effect. In the first ten minutes the money makes the army, not the wish. So Pakistan lets a low water pass instead.
- Very heavy tanks for Russia: 7 to 15 points weaker.

## The measurements

They are being made.

## To measure again

```
dotnet run -c Release --project src/SpeedTest -- characters 20 Medium until=6,10,60 to=a.csv map="Wadden Sea"    the same matches with and without characters
python3 tools/characters.py wins a.csv         who wins how often, with and without
python3 tools/characters.py traits 10 a.csv    what each of them did in the first ten minutes
python3 tools/characters.py tell 10 a.csv      how often a stranger names the commander from that
dotnet run -c Release --project src/SpeedTest -- characters 10 Medium half=with minutes=18 paths=ways to=b.csv map="Wadden Sea"
python3 tools/paths.py ways.jpg ways           the ways of everybody, a map for each commander
```

`table=FILE` tries another table, `counters=FILE` lets the enemy of each commander fight as that file says: somebody who knows the habit and uses it. `characters=none` turns them off in every other mode of the tool.
