# An evening with 0.34

Everything that came into 0.34 is played together, by eye, with [`tools/hand.py`](player.md). The task: [next/fourth-evening.md](next/fourth-evening.md).

## What was played

| | Match | How it went |
| --- | --- | --- |
| 1 | Egypt against the United States, Hard, Storm Coast, day, rain, from the menu and the first building | lost at 13:49 |
| 2 | Germany against Russia, Admiral, unlimited money, Northern Fjords, dusk, fog | the base was broken at 5:29 |
| 3 | The United States with a French computer against Russia and China, Hard, Great Delta, night. A computer led the base until 8:00 | to 9:52, one attack with the whole army |
| 4 | Survival, Pakistan with a Medium friend, Hard, Salt Coast, day and night, fog and sandstorm. A computer led until 9:00 | waves 3 to 6 beaten, to 21:46 in wave 7 |
| 5 | Mission The Stove, Medium | to 9:37, lost: no turret in the base |
| 6 | Conquest, France, Medium, the region Heron Town | the map of the war and the first seconds |

## The list, worst first

| | Where | What I wanted, what happened | State |
| --- | --- | --- | --- |
| 1 | 1, 5:00 to 7:30 | One boat shoots at the gold truck beside the base. The boat is driven off, the gold is free, but the truck drives alone over the open sand to another field far away. Income: 2,080 at 4:56, 690 at 7:00. Nothing says why | repaired, in the rules: the truck of a person waits at home and goes back to the gold beside the base after 15 seconds. Trucks of computers do as before. `GoldTests` |
| 2 | 5, 8:54 | "Stop the stove": the ring lies around an empty lake and moves. The giant in it is not shown until somebody stands beside it | repaired: a giant that the goal marks is seen. `MissionTests` |
| 3 | 5, found by that test | A giant of 220 tons walks into a wood and is gone. In the rules a wood hid him like a soldier | repaired: no wood hides a giant |
| 4 | 1 | Chance gave the enemy mint. On this coast shallow water and surf are mint: his ships before my base look like foam | repaired: chance gives mint last. Whoever chooses it has it |
| 5 | 1, 2 | Order something with a click, then watch the base: the card of what was ordered stays as long as the mouse rests, over a third of the base and over the fight in it | repaired: it goes with the press. Before only for a beginner |
| 6 | 2, 4:01, 4:36, 5:29 | "Ice 17 s: drive around" stands over my own barracks and my main building. Nobody drives there, and the sign hides the building that is hit | repaired: no words where an own building stands. The ice itself is still seen |
| 7 | 2, 5:05 | Fog at dusk: one pale soup. Shots come out of it, who shoots is not seen, and the own tanks lose their colour | repaired: at dusk it is a third thinner. By day and by night as before |
| 8 | 6 | Flooded rice plots in the base are as pale as the clouds: they look like holes in the land | repaired: brown and green with mud |
| 9 | 2 | Northern Fjords at dusk: dark and orange spots over the whole base, like camouflage. Storm Coast has them in violet | repaired: the heather is half as strong and no longer violet |
| 10 | 6 | Two clicks on a region of the war, and nothing is chosen any more: the second press took it back | repaired: it stays chosen |
| 11 | 1, 1:04 to 2:44 | "The Gold Smelter is being made" for a minute, while the Foundry is made and the smelter waits | repaired: the guide names what is made |
| 12 | 2, pause | The page of the pause says "8 the enemy's" about vents that I have never seen | repaired: it counts what was seen |
| 13 | from the test `eleven` | "Handle is not initialized": the pictures in the colour of the player were let go beside the drawing. Rare, and it can end the program | repaired at the same time in the shared state, deeper and with a proof. That repair is taken, mine is gone |
| 14 | every match | The loading screen always begins with the same sentence, "Hold V". On a fast machine nobody sees another one | repaired: every match begins with another one |

![One shot at the truck: the income at 4:56 and at 7:00](../design/shots/fourth-evening-truck.jpg)
![Mint ships in mint water, and a fight in the fog](../design/shots/fourth-evening-find.jpg)
![Ice: drive around](../design/shots/fourth-evening-ice.jpg)
![Flooded rice plots, before and now](../design/shots/fourth-evening-rice.jpg)
![A base at dusk on Northern Fjords, before and now](../design/shots/fourth-evening-dusk.jpg)
![Fog at dusk, before and now](../design/shots/fourth-evening-fog.jpg)

## Matches of before

Recordings of 0.34 with a person in them can run differently, for three reasons, and all three are mistakes that were repaired in the rules: the truck of a person goes back to the gold at home (1), a mission shows the giant that its goal marks (2), and no wood hides a giant (3). Matches between computers alone change only when a giant walks through a wood.
