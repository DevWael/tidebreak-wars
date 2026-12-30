# A second player who knows nothing

Played with `tools/hand.py` from the state fe23c8c3, by pictures only. Known before: the rules for threads, words and the design system (they name parts of the screens). Not read: any other page about the game, its code, its tests, what the first one wrote.

**Not as asked:** rounds 3 to 5 are played by a helper who is a stranger too (hand "two"), at the same time on the same machine, so both games were slow. Quiet stretches were jumped over (`jump`). Some wrong presses came from that and are marked in the notes.

## The worst, worst first

Bold: the first stranger had it on his list too, so it was not repaired well enough.

| | What happened | What it cost | Now |
| --- | --- | --- | --- |
| 1 | **Where is the enemy?** Seven "?" on a black map, he was in the sixth | 11 of 21 minutes of the first match | The easier first match (ground known, a sign to the enemy, two tanks more, few cards) was there all the time, but opening the page behind PLAY switched it off, and only QUICK MATCH gave it. Now PLAY gives it too. `Newcomer.Ease`, `MatchChoice.IsUsual` |
| 2 | CONTINUE: "This save cannot be loaded because of a fault in the game" | the match | Every save was refused once a page with an upgrade had been open. Repaired in the shared branch at the same time (`BattleMemory.Fits`) |
| 3 | **Signs beside the clock without words.** A red ship, a red way on the map to my base: I take my seven tanks home against a landing. It was the ghost ship | 90 s of the whole army | Land and sky warn in amber, red is only the enemy, and each sign has its name. In the first match there is neither weather nor wild land |
| 4 | "1 vehicle in danger", I press it to help: it only shows me how he drowns | nearly a tank | A press brings all of them to safety, a right-click looks there |
| 5 | **A building is READY on another page** and everything behind it waits | 60 s | The key of that page is green as a whole, not only a dot |
| 6 | **A press before READY orders one more** | 2 times, the helper 4 times | In the last quarter of the work (at least four seconds, two before) it counts as "place it": the card is lit, and further presses order nothing, also when the money has just run out |
| 7 | The income is 680, then 2,070, then 680 again; "enough in 1:52", 20 s later "in 0:10" | I look for a fault | The mean of a minute and a half. Only on the screen: rules and computers have theirs |
| 8 | The air photo is chosen and costs 15, I have 14 | the power | The price stands on the choice |
| 9 | Two against two: two flags at the time, four play | - | All flags of both sides |
| 10 | **"the sea is there first"**, in red, while the sea leaves and all is well | read, not believed | "waits for the sea", in gold |
| 11 | "Work stopped by the sea or a hacker" | - | One of the two, the right one |
| 12 | A choice of country moves the panel, the next press meets nothing | 1 press | It stays |
| 13 | A right-click on the point of the sign COVE VENT sends the army to the meadow below it | 90 s | The point belongs to the sign |
| 14 | **"Work stopped"**: much ordered at once, and nothing gets ready | a hangar | open |
| 15 | **The Mount: seven of nine minutes waiting** | 7 min | open, belongs to the story of the mission |

**Found later: by the helper, and when I played again**

| | What happened | Now |
| --- | --- | --- |
| 16 | **Soldiers without heads and legs.** Under the flag of the victory stand eight coats with rifles. From the usual height nearly every soldier of every country was so: riflemen had 1% of their legs, others 0% of their head | Whole people, with the same number of triangles (about 260). The old way left corners out of the whole man, and small pieces went first; now each piece becomes a box in its own colour. `Coarser.Man`; the part `warriors` looks at all of them |
| 17 | "no way there" stands at the mouse, exactly on the enemy base that I am sent to | It is only said where a tank can never stand. A building under the clouds is no such place |
| 18 | A bomb with a clock: two minutes of fear, and it was the silo of the friend | Each such sign has the flag of its owner, green round it for a friend and red for an enemy |
| 19 | An extractor for 1,200 is ready and has no vent; all that waits behind it stands still for 1:40 | Its card has a red sign as long as no vent is free for it, before the order too |
| 20 | The power is in the hand, a press on the small map only moves the view | It is used there, as on the ground |

![Above: the soldiers at the end of a match before. Below: now](../design/shots/second-stranger-soldiers.jpg)

## Played again

| | First time | Again |
| --- | --- | --- |
| Easy: enemy base known | 19:39, in the sixth of seven places | **6:46**, a sign with an arrow leads there |
| Easy: end | won, 21:07 | won, about 20:50. I was not faster: I began to march when the sea came, and it kept my ten tanks at home from 10:00 to 18:00 |
| Easy: minutes in which I searched or turned back for nothing | 11 + 1.5 | 0 |
| Easy: buildings ordered twice by a press too early | 2 | 1, at 0:04 before the end while the money was gone: repaired after that |
| Medium: end | lost, 16:50 | lost, 16:16. Fourteen Panthers went into a full base while I jumped over the time |
| Medium: why I lost | stands nowhere | "Lost most to: Thunderhead ×10. Answer: Chameleon", and the curve marks 14:56, the minute of my attack. (The first time the page was probably not ready yet on the slow machine; nothing was changed there) |
| Medium: where the enemy is | found by walking | the air photo, whose price now stands on the choice, showed all of his base at 13:50 |

Hard was not played a second time.

![Medium, again: the page says what broke me](../design/shots/second-stranger-defeat.jpg)

## The best moments: they must stay

1. **The sea closes behind the tanks** in the gate of The Mount, with a red sign over the two that are late. Nothing has to be explained.
2. **The silo bursts with 1:30 left** on its clock, while my own base is almost gone (Medium). Of the same kind: the air photo tears the clouds open, and the whole enemy base lies there.
3. **92 units arrive as one front** at the enemy base (helper). And with a friend: a purple arrow runs from him to the building that I pointed at.

## Open, and whose it is

- "Work stopped" when much is ordered: nothing gets ready at all. The rules share the money among all orders. (Economy)
- Unlimited money is for the computers too, and nothing says so: on Medium eight vehicles come at 5:30, before the first own tank. (Rules page, computer)
- On a long march the army becomes a string and arrives one by one; past an enemy base it lost 21 of 92 without a word. (Ways)
- Losses far from the view: the strength goes from 20 to 14, and nobody knows what died. (Alarms)
- The choice of a country does not say who is strong at sea or in the air. (Countries)
- The three tools for the friend are small pictures without words; asking for a place that nobody has seen gives no visible answer. (Friends)
- The Mount: seven of the first nine minutes are waiting. (Missions)
- Not understood: the orange ring with teeth around my tanks and trucks (Hard, 6:50).

![The first match behind PLAY, now](../design/shots/second-stranger-first-match.jpg)

## Notes while playing

Played: The Mount, Easy, Medium and Hard (I); unlimited money three times (Medium lost, Medium given up, Easy won with 96 units), 2 against 2 on Easy (**not finished**, stopped at 24:05), and USA against Egypt on Coral Isles with unlimited money, won at 14:10 by eight gunships alone; its ships did nothing (helper).

### 1. Fresh computer
- First screen: PLAY is the great key, but below it stands "Mission, The Mount". I want a match against a computer. QUICK MATCH or PLAY? I press PLAY.
- PLAY starts the mission at once. Good: goal, ring and keys at the foot are understood in five seconds; Q, A, press on the fort works at the first try.
- The mission begins with 50 seconds until the sea comes, the sign turns orange while my tanks are still on the sand. Do they drown? Nothing says so. (They were still dry 60 s later.)
- "Mount Vent - Enemy", and when I arrive "The enemy is taking it". He had it already? What a vent is, nobody says.
- BEST: my tanks at the gate, red signs over the two that stand in the water's way, and the sea closes behind them. Nothing had to be explained.
- From 1:05 to 3:10 in the mission I hold a fort that nobody attacks: two minutes with nothing to do. Then one tank and one boat, dead at once.
- "That thing is not ours": I look there and see a tiny statue in dark water that does not move. The surprise of the mission is weak: small, far, in fog. What it did to me I never saw.
- Hold until the sea leaves, 4:33: I did nothing at all and it went well. With the wait before: seven of the first nine minutes I only watch.
- "Destroy the mast" while the sea LEAVES: at the target stands in red "in 1:38, the sea is there first". Untrue as it reads, the order worked and I had won 100 s later. A stranger waits here. A second line, "Mud: slow for tanks and wheels", lies on top of it, and "Enemy Mast" on the ring.
- BEST: the victory: my men cheer on the wall under two flags, my own tanks stand below.
- After the mission the first screen is another one: six words at the left, PLAY now says "Kinds of match" instead of the mission. YOUR MATCHES says NO MATCHES YET although I have just won one.
### First match (Easy, Egypt against Germany, Storm Coast, all as offered)
- The page before the match: understood in three seconds, START in one press.
- "Extractor Bunker: build it on a vent that you hold." The vent beside my base is "Free". How do I hold it? Nobody says it.
- I press the Extractor a moment before it is ready, to place it: now two are ordered.
- PLACE THE GOLD SMELTER: near what? No gold is in sight and nothing points to it. I place it anywhere.
- Vehicles: Crossing Rig, Mule, Static, Domna, Thunderhead, Magnet Crane. The hint says I need tanks. Which card is a tank? From names and small dark pictures I cannot tell. I open one card after the other.
- GOOD: income jumps from 690 to 2,070 when the first gold arrives, and the card of a locked thing shows a picture of what opens it.
- A sign COVE VENT with an arrow at the edge of the picture. I send my army there with a right click on the sign: they drive to the ground under the sign and stop in the meadow. Cost: 90 seconds, I noticed late.
- The number under my money is once +2,070, once +680, though nothing was lost. Is something wrong with my gold? I look for the fault and find none.
- "Save for the Bulwark, enough in 1:52" - 20 seconds later "enough in 0:10". The same jumping number.
- A sign with a cloud and 0:56 appears beside the clock of the sea. A cloud of what? I do not know what it wants from me.
- The red sign "1 vehicle in danger": I press it, so that it helps. It only shows me the tank. The tank stays in the water. That B would save it stands small under the sign.
- The cloud was fog: suddenly half of my picture is grey, in my first match, in the same minute as sea, second vent and first tank. "Work stopped" where my income was: no money, two buildings wait. Too much at once.
- The extractor under water: "Use sea legs, F, 179 more". Understood at once. (But the words "Under water", "Floods: stops in high water" and F are three lines on the place I look at.)
- BEST?: a red ship with a clock, and its way drawn in red on the small map: an attack from the sea comes to my base in 1:10. I know where and when, and I turn my tanks round.
- NOT BEST BUT WORST: the red ship was no attack. The clock ends, nobody comes, the sign turns white and counts again. Under the mouse it says GHOST SHIP. My seven tanks drove home and waited there for a minute and a half. A red sign, a red way on the map: that is "an enemy comes" in every game.
- "Find the enemy base": seven places with ? on the map. I drive from one to the next. At 13:40 I have seen three empty meadows and no enemy, and no enemy has come to me. This is the longest part of my first match, and nothing happens in it.
- OIL RIG - Enemy. Six tanks round it, I right-click it, they drive close and stop. Neither shot nor taken, and no word why.
- First enemy at my base at 16:20: four or five men. Dead in ten seconds, I saw the craters.
- A star with a green dot: I may choose a power. I take the air photo, to find the enemy at last. It costs 15, I have 14: I choose something and cannot use it. The price was not on the choice.
- 19:39, the enemy at last, in the SIXTH of seven places: it was the one nearest to my own base. I had begun at the wrong end. Eleven minutes of search.
- BEST: the end of the base: four buildings burst in one minute, my tanks drive through the pieces, then the camera looks over my turrets at the smoke. 21:07, won.
- The three powers of the second choice came at the moment when the match was over. 114 points, one power chosen, none used.
### Medium, Germany against Iran, Sunken Harbour
- PLACE THE WAR HANGAR, "F without sea legs": I switched the sea legs on once in the last match, for one building in the water. They are still on, in a new match, on dry land. Do I pay more for each building?
- 11:10: a landing from the west, my main building is gone in under a minute, and twelve Panthers stand 60 m away. (I looked away: my mistake. But strong tanks that stand beside it and do so little feel weak.) GOOD: the card "Harbour Command lost, BUILD A NEW ONE" tells exactly what to do.
- BEST: 14:50. My base is almost gone, the clock of the enemy missile runs, I throw everything into the enemy base, and the silo bursts with 1:30 left. The clock is gone.
- "HARBOUR COMMAND LOST. Work stopped by the sea or a hacker." Which of the two, and where? I see neither.
- Lost at 16:50. The page gives me two medals and a curve that falls from the middle on. What broke me (the landing at 11:00 at my main building) stands nowhere. I know it only because I saw it.
### Hard, Germany against China, Sunken Harbour
- A War Hangar stands READY and I do not see it, because I am on the page of the vehicles. Meanwhile barracks and gold refinery wait behind it: 60 seconds lost. Only a tiny green dot at the tab.
- 6:07 the gold beside my two refineries is gone, all of it. The trucks stand there. Nobody says that gold ends, or where the next is.
- 6:50 attack of five tanks, my second hangar burns. I have 1 money: four tanks, two turrets and a plant were ordered together, so nothing at all gets ready. Nothing shows what is paid first. I learn: order little.
- My trucks and tanks have an orange ring with teeth. Something is done to them, I do not know what or by whom, and I cannot find out: no word under the mouse.
- Hard: lost at about 9 minutes. "The enemy destroyed your base." I know why: two refineries on one small field of gold, hovercraft before tanks, everything ordered at once. (Some of it was my slow hand.)
- FOUND, the reason for the eleven minutes of search: the easier first match (ground known, two tanks more, a sign to the enemy, no fog of the weather) exists, but only without the file match.cfg, and opening the page behind PLAY writes it. Only QUICK MATCH ever gave it.
