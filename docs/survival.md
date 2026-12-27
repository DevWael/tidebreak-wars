# Survival

You hold a base on a big shore, alone or with one computer friend, against waves that grow. Twenty waves are a victory. Then you may go on without end. This page says how it works, why it was decided so, and what was measured.

## For players

- **To play it:** PLAY, then Survival beside the level. ALONE next to it opens the choice of a friend. The level is that of the waves. You start at the place and in the colour that you chose on the set-up. The set-up shows your best wave for each level on this map.
- **The panel on the left** says which wave comes, when, what it brings, how many, and from which side. The arrows on the small map show the same: sand for land, blue for the sea, white for the air. The side is that seen from the base it comes for.
- **Enter** or a click on CALL IT NOW starts the wave at once. You get brine-fire for each second you give away, more in later waves. With unlimited money everything you have is repaired instead, one percent for each second, 50 at most.
- **The sea decides who comes.** At Ebb tanks and soldiers drive over the dry ground, at Flood boats land soldiers and later warships come. While the sea moves both come. From wave 5 on aircraft come now and then, and from wave 13 on in two waves of three.
- **Every fifth wave is a great one:** 40% larger, over land and sea at the same time.
- A wave of which nothing is left brings 250 brine-fire for the first wave and 50 more for each later one.

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| What ends a wave? | Nothing is left of it, or three minutes are over | One hidden boat must not stop the match. What is left fights on beside the next wave, so waiting does not help you. Only a beaten wave is paid |
| What if a unit gets stuck? | After 30 seconds without a shot and without 15 m of way it goes for another building. After 60 seconds it leaves: out of sight it is gone, in sight its crew blows it up | Nothing stands for ever |
| When is it over? | When your last building that makes something falls (headquarters or factories) | The same rule as in every match with bases. Vents and turrets alone do not hold a shore |
| And after wave 20? | You have won, and nothing takes it from you. The record has it at once. You choose: go on, or stop as the winner. If you fall later it is still a victory, with more waves | Who has won shall dare to go on |
| The friend falls | You get his units, buildings and money, as with every ally. The waves shrink to those for one | He was half of the target |
| You fall, the friend stands | It is over | It is your match. Nobody wants to watch a computer |
| How large are waves for two? | 17/8 of those for one. Each gets a part of his own | Two bases earn more than twice, and help each other |
| Do the waves see through the clouds? | They always know where your buildings are | They have no scouts and no base. It would only make them stand around |
| Do they have a base? | No. They come from the open ground or sea about a minute of driving away, never out of what you see and never beside your guns | So there is nothing to destroy, and pressing forward is not the way out |
| Places to capture? | As you chose in the rules, on at first. The waves never take one, their soldiers only stop you while they stand there | An oil rig or a fort is a good reason to leave the base in a break. But you cannot be everywhere, and a fort that turns against you because a wave passed by would be no fun |
| How many at once? | 240 units, and 400 with unlimited money. The rest of the wave waits for room | More do not find the way to one base, and a tick stays short |
| Without end? | Waves grow up to number 200 and are never worth more than 3 million. From wave 17 on their crews are veterans | Numbers stay in bounds |

## The levels

What the first wave is worth, in brine-fire, and the times:

| Level | First wave | Before the first | Break |
| --- | --- | --- | --- |
| Easy | 700 | 4:30 | 1:20 |
| Medium | 1,150 | 4:00 | 1:10 |
| Hard | 1,500 | 3:30 | 1:00 |
| Admiral | 2,300 | 3:00 | 0:50 |

Wave n is worth n x (8 + n) / 9 times the first one: wave 10 is 20 times as large, wave 20 is 62 times. On Hard and Admiral the waves also have the better crews that computers of these levels have everywhere. With unlimited money they are 1.7 times as large at the start, and at wave 20 2.3 times on Medium, 3.0 on Hard and 3.7 on Admiral.

**More than there is room for.** Only so many units of the waves fight at once, so from some size on more money changed nothing. A wave worth more than 220,000 therefore brings the dear units first, and for each 150,000 its crews are one rank higher. With earned money only the last waves on Admiral reach that.

## What was measured

A computer stood in for the player (December 26, 2026, slow sea, places to capture on). **It is one match each, so a wave or two more or less mean nothing.** A dash was not measured with places. The numbers of Storm Coast are from its smaller land with four start places.

| Waves survived, both on the same level | Storm Coast | Salt Coast | Great Delta | Northern Fjords |
| --- | --- | --- | --- | --- |
| Easy | 10 | – | – | – |
| Medium | 21 | – | 21 | – |
| Hard | – | 23 | – | 19 |
| Admiral | 20 | – | – | 19 |

- **Without places**, shortly before: Easy 6 to 7, Medium 17 to 21, Hard 18 to 21, Admiral 15 to 19 on the four maps. So places help by one to four waves.
- **Another level than the own:** a Medium player on Storm Coast held 26 Easy waves, 10 on Hard and 4 on Admiral. A Hard player held 7 on Admiral (Salt Coast). These four are without places.
- **With a friend:** Hard with a Medium friend held 16 on Storm Coast, without places.
- **Unlimited money:** Medium 16 on Storm Coast. Admiral 23 on Storm Coast, but on Salt Coast still all 30 that were played. An Admiral player against Hard waves held 30 on Great Delta. So with unlimited money the twenty waves can be won on the highest level by who plays as well as the best computer.
- **Every wave had contact with the base,** in every match. 1% to 9% of the units withdrew because they got nowhere.
- **Time of the rules for a tick,** of 50 ms: 0.2 to 3.6 ms on average with earned money, 5.6 to 6.9 ms on Hard and Admiral with unlimited money, 99% below 25 ms. The worst are 110 to 250 ms, mostly when a wave is planned. That is one short stop in a wave, in the thread of the rules and not in the picture.

![The break before a wave](../design/shots/survival-break.jpg) ![A great wave comes to the base](../design/shots/survival-great-wave.jpg)

## For builders

| Code | What it does |
| --- | --- |
| `src/Rules/Match.Survival.cs` | All rules: `Survival` is where the match stands, `PlanWave` chooses what comes, `FindEntries` from where, `Lead` keeps them going |
| `MatchSetup.Survive` | A set-up. The last player owns the waves. He has a country and a level, but no base and no computer that thinks for him |
| `game/Battle.Survival.cs`, `WavePanel.cs`, `Minimap.Waves.cs` | What the player sees of it |
| `game/SetupScreen.Survival.cs`, `MatchChoice.Survival.cs`, `GoalScreen.cs`, `ResultScreen.Survival.cs`, `Main.Survival.cs` | The screens |
| `src/SpeedTest/Waves.cs` | The measurement: `waves 1 Admiral Admiral rich map="Salt Coast"` |
| `tests/Rules.Tests/SurvivalTests.cs`, `game/SelfTest.Survival.cs` | The tests |

- **Orders** are `CallWave` and `EndSurvival`, so a replay has them. `Match.Survival` is null in every other match, and then nothing of this runs.
- **To see a match** of it: start the game with `--survival` and, if you like, `--friend=Medium`.
- **The voice** says nothing about the waves: the sound and the card tell of them ([wording.md](wording.md)). When the last wave that counts is beaten the announcer says the line of a victory. The commanders of the enemy say nothing in this mode, because their lines are about bases that the waves do not have.
- **A new kind of unit** comes in waves when its role stands in `_byLand`, `_bySea` or `_byAir`, with the wave from which on it comes and its share of the money.
