# Three evenings with the long modes

Somebody who has bought the game plays the modes that are not the usual match: CONQUEST, RIVALS, Survival, the daily challenge, the sharp battles and the missions. This page says what was found, what was changed, and what is not known.

## The twenty worst, and what became of them

| | Where | What was wrong | Now |
| --- | --- | --- | --- |
| 1 | Conquest | The first three or four battles were all on Storm Coast: 18 regions shared 5 maps | Each region has land of its own |
| 2 | Conquest | Nothing said what a choice costs. A region was gone without a word | The card says what stays undefended and whether it holds, or what a defeat costs. The page after the battle names what was won and lost, and on the map a lost region burns before any key can skip it |
| 3 | Rivals | No goal, no order, no count. The golden key offered the same rival on the same coast again | A cup for each level: ten flags light up. After a win the key leads to the next rival, and after the tenth the cup stands in the middle of the page |
| 4 | Survival | Twenty waves gave a small dark box, a beaten wave one line | A beaten wave has a moment over the field, a great one a larger one with horns. The twentieth is a victory, with the whole way below it |
| 5 | First screen | Survival was four presses deep, the sharp battles the fifth tab of the missions | Survival is a word of its own on the first screen, and the sharp battles are the first page of the missions. The thread one-game built it |
| 6 | Six Trucks | Three dead minutes after the trucks were home | It ends when no own fighter is left to change anything |
| 7 | Sharp battles | Victory among living enemy tanks | They turn round and leave. The film of the battle still shows them |
| 8 | Daily, Conquest | About 14 minutes without a sign of the enemy | In Conquest the coasts are smaller: 1.0 to 1.5 km and not 2. In all modes a question mark on the small map stands at each place where a base can be. With one or two scouts the enemy was found at 6:40, 6:45 and 8:50 |
| 9 | Conquest | The goal was not on the map | The bar of the player has all 18 parts |
| 10 | Survival | One straggler kept everybody waiting | The last three show on the small map, and a press on their number leads to them |
| 11 | Saves | A battle of the war looked like any match | CONTINUE and the page of the saves say Conquest |
| 12 | Sharp battles | "2 / 2" did not say whether the star was still there | The last one that may be lost is a warning colour, a lost star is crossed out, and each step shines |
| 13 | Give and Take | The name of the mortar lay under its health bar | Told to the thread one-game |
| 14 | Conquest | The fall of the enemy's main building had no moment | Open |
| 15 | Daily | No word on what a win brings, or that old days can be played | Each open day has an empty ring for its tick, today a golden one. The page after a won day shows the last seven days and the row, and its golden key leads to the calendar |
| 16 | Survival | "A victory needs 20" stood there after the victory | Gone |
| 17 | Survival | After START NOW a wave can come from another side than the one that was named | It comes from the side that was named, in 162 of 162 waves that were called early. Before it was 144 |
| 18 | Conquest | The gifts of the regions are not recognised | For the first 40 seconds the name of the region and what it gave stand over each gift |
| 19 | Survival with friends | The card is a row of riddles | Each of the next two waves has one line in words: "Most come for United States", "Large landing" |
| 20 | Rivals | Loading and pause said "With bases" | They say Rivals |

Found later and changed too: NEXT BATTLE of the sharp battles skipped the page with the only hint, and two counts lay over their words. The first mission let the army wait for four minutes until high water; now it is about two and a half.

Found on the second round, by playing the modes to their end, and changed:

- **Conquest, Easy:** one missile at 21 minutes razed the whole base of a beginner. As long as the enemy plays on Easy there are no big weapons in the war.
- **Conquest:** many regions won at once pushed the page after the battle out of its frame. They stand in two lines now.
- **Missions:** after the peace in the last mission of the third campaign the armies still shot, and an enemy tank stood on the ruin in the victory picture. Attack orders end with the peace, and enemies without a name leave the last picture of every mission that is won. After the last mission of a campaign the golden key leads to the first one of the next, and not into the same one again.
- **Survival with friends:** who had lost every building saw BUILD THIS in gold on a card that said "Needs Command Bastion", for the Command Bastion itself. The cards name the base vehicle now, which only a friend can send. When it comes it stands where it was made, far away, and nothing led there. Now its picture at the edge does, and so does the key for the base.
- **Vents only with a friend:** for who came as a guest the rows of the score were exchanged: YOU stood on the row of the other one. The own row is the first one now, whichever side it is.
- **Tournament:** who only watched read YOU on the loading page, in the place of one of the two who play. After the last match nothing said that the tournament is over: the page of that match shows the cup with the name now. Two people are called by their names there and not both "Egypt".

Seen and left as it is: in a tournament of three somebody can have won before the third match, and it is played all the same, because everybody plays everybody. An Easy day with unlimited money is not easy: the computer had a second base and airships after 18 minutes, and lost against early gunships in 5:39. Tanks that wait at the shore for low water can be shot from the other side: 10 of 24 were lost in five minutes.

Found later and changed ([mission-pace.md](mission-pace.md)): mission 2.1 asked for a hold of nine minutes, and "Open the crates" did not count. Open: the record says "No matches yet" after won missions, which [record.md](record.md) means so. A loaded battle runs at once.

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
- **Second round, December 30:** the third campaign's last mission, won in 16:19. Six rounds of a war as Egypt on Easy: one attack lost after 24:43, one won in 4:05 that brought two regions, three given up, one region of our own lost because nobody defended it, in 16:20. The easy day of December 22: once both bases were razed, the second try was won. Survival with a friend on Easy, 20 waves in 76:42: two windows, two bases that fell in wave 12, and two computers on Admiral who carried the rest. A tournament of three on Sunken Harbour, vents only, three matches of 7 to 8 minutes.
- **What was not a real person there:** the third one in the tournament was a session without a picture that never gave an order, because three windows need more memory than that computer has. Survival and the tournament ran with more patience for a slow computer than the game has, in a copy that is not in the game: with a picture each second or two the match would have stood still.
- **Not reached:** a tournament in which all three fight, and a whole war to its end.

## What the armies that go as a front have changed

Seen in these matches, not measured. CONQUEST and the daily challenge felt easier on Easy: tanks on an attack turned back to the shore by themselves when the sea came, and none of them drowned. An attack over low ground takes longer, because the tanks wait for the ebb and only what swims goes on, and dies alone there. Whoever leaves tanks standing on low ground still loses them. For Survival there is nothing to compare: before, only its first two waves had been played by a person.
