# Three evenings with the long modes

Somebody who has bought the game plays the modes that are not the usual match: CONQUEST, RIVALS, Survival, the daily challenge, the sharp battles and the missions. This page says what was found, what was changed, and what is not known.

## The twenty worst, and what became of them

| | Where | What was wrong | Now |
| --- | --- | --- | --- |
| 1 | Conquest | The first three or four battles were all on Storm Coast: 18 regions shared 5 maps | Each region has land of its own |
| 2 | Conquest | Nothing said what a choice costs. A region was gone without a word | The card says what stays undefended and whether it holds, or what a defeat costs. The page after the battle names what was won and lost, and on the map a lost region burns before any key can skip it |
| 3 | Rivals | No goal, no order, no count. The golden key offered the same rival on the same coast again | A cup for each level: ten flags light up. After a win the key leads to the next rival, and after the tenth the cup stands in the middle of the page |
| 4 | Survival | Twenty waves gave a small dark box, a beaten wave one line | A beaten wave has a moment over the field, a great one a larger one with horns. The twentieth is a victory, with the whole way below it |
| 5 | First screen | Survival was four presses deep, the sharp battles the fifth tab of the missions | Agreed with the thread one-game: Survival goes into the first list of the set-up page and the sharp battles become the first card of the missions. That thread builds it |
| 6 | Six Trucks | Three dead minutes after the trucks were home | It ends when no own fighter is left to change anything |
| 7 | Sharp battles | Victory among living enemy tanks | They turn round and leave. The film of the battle still shows them |
| 8 | Daily, Conquest | About 14 minutes without a sign of the enemy | In Conquest the coasts are smaller: 1.0 to 1.5 km and not 2. The daily challenge is as it was |
| 9 | Conquest | The goal was not on the map | The bar of the player has all 18 parts |
| 10 | Survival | One straggler kept everybody waiting | The last three show on the small map, and a press on their number leads to them |
| 11 | Saves | A battle of the war looked like any match | CONTINUE and the page of the saves say Conquest |
| 12 | Sharp battles | "2 / 2" did not say whether the star was still there | The last one that may be lost is a warning colour, a lost star is crossed out, and each step shines |
| 13 | Give and Take | The name of the mortar lay under its health bar | Told to the thread one-game |
| 14 | Conquest | The fall of the enemy's main building had no moment | Open |
| 15 | Daily | No word on what a win brings, or that old days can be played | Open |
| 16 | Survival | "A victory needs 20" stood there after the victory | Gone |
| 17 | Survival | After START NOW a wave can come from another side than the one that was named | Open. It is the rule that nothing starts in sight |
| 18 | Conquest | The gifts of the regions are not recognised | Open |
| 19 | Survival with friends | The card is a row of riddles | Open |
| 20 | Rivals | Loading and pause said "With bases" | They say Rivals |

Found later and changed too: NEXT BATTLE of the sharp battles skipped the page with the only hint, and two counts lay over their words. The first mission let the army wait for four minutes until high water; now it is about two and a half.

Found later and open: mission 2.1 asks for a hold of nine minutes. "Open the crates" does not count. The record says "No matches yet" after won missions, which [record.md](record.md) means so. A loaded battle runs at once.

## A coast for each region

Five regions keep a hand-made map, the other thirteen have a coast that the game draws from a number ([new-coast.md](new-coast.md)). A war that was begun before keeps the maps it began with. With friends the five large maps stay, because they need up to eight places. `own` in `data/conquest/coast.json` is the number, `seats` the two start places.

The first thirteen were chosen by their looks, and that was wrong: on one of them a start place lost 23 of 24 matches. So 42 coasts were measured, Medium against Medium, in three rounds. Twelve matches for each pair of neighbours, then 48 for what looked even, then 48 or 96 new ones for what still did. The third round is needed: of twelve coasts that were even over 48 matches, six were not over the next 48. Every coast here won between 45 and 55 % from both places in the third round, whose matches are the ones in the table.

| Region | Coast | Start places | New matches |
| --- | --- | --- | --- |
| Sealhaven | 76 | 1 and 4 | 52:44 |
| Ice Gate | 140 | 1 and 4 | 47:49 |
| Northlight | 28 | 3 and 4 | 47:49 |
| Gull Rocks | 74 | 2 and 3 | 25:23 |
| Windmoor | 82 | 3 and 4 | 24:24 |
| Old Harbour | 120 | 1 and 4 | 52:44 |
| Stone Ford | 122 | 1 and 2 | 49:47 |
| Lotus Fields | 104 | 1 and 4 | 24:24 |
| Heron Town | 296 | 1 and 4 | 47:49 |
| Salt Pans | 168 | 3 and 4 | 47:49 |
| Amber Dunes | 136 | 1 and 4 | 47:49 |
| Clove Island | 102 | 3 and 4 | 26:22 |
| Lantern Island | 22 | 1 and 2 | 24:24 |

They last 17 to 20 minutes. Sealhaven had 48 more new matches before, 28:20, so it is the least sure of them. With 96 matches the true share can still be ten points away, with 48 about fourteen.

A number means another coast when `Coast.Version` goes up. Then these have to be measured again, each with the sea of its region: `dotnet run -c Release --project src/SpeedTest -- pairs 96 Medium places only=3-4 map="New Coast 1.28" sea=Slow from=40000`.

## What a fresh judge said

Somebody who knew nothing of the game saw both versions without being told which one is new. The new one won on the first screen (which had Survival and the sharp battles then), the page of the rivals, the page after a rival, the page after a battle of the war, and the end of twenty waves. On the card of the war neither won: "Not defended, Holds" was not understood. It says "Attacked meanwhile" now, the flags that wait are brighter, the one just won shines on, and the parts of the great waves are gold like the others. The judge has not seen these last changes. "Sharp battles" as a name told the judge nothing.

![The map says what is attacked meanwhile](../design/shots/evenings-war.jpg)

![Ten rivals and the cup](../design/shots/evenings-rivals.jpg)

![A beaten wave](../design/shots/evenings-wave.jpg)

## How it was played

By looking at pictures of the window and pressing keys, with `tools/hand.py`, on a computer without a graphics card. Two players, about two and a half hours.

- **Really played:** the first battle of a war (21 minutes, nearly lost, given up), the second one to minute 23, two waves of survival, three sharp battles, the first mission, 15 minutes of the daily challenge, a coast of our own, a loaded battle, a replay with its film.
- **Won with a cheat that is not in the game:** two and a half battles of the war, both matches against rivals, waves 2 to 20. There only the pages and the course can be judged, not how hard it is.
- **Looked at again after the changes:** a first screen that is gone again, a new war, the first seconds of a battle on the coast of Windmoor, and one beaten wave. There the word for the wave did not show, because one slow picture used up its time; it does now. The other changes were seen in pictures and tests, and nobody has played a whole evening with them.
- **Not reached:** the cup of a tournament in PLAY TOGETHER, a whole match of survival with a friend, the end of the daily challenge, missions of the third campaign.
