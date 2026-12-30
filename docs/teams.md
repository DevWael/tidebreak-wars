# Teams on the screen

How two to eight teams are told apart. The rules of such matches are in [rules.md](rules.md); this page is about `game/Sides.cs` and what uses it.

## Who is who

- **The colour says which player it is, the sign says which team.** Each player has a colour that nobody else has. All players of a team have the same sign.
- Your own team is always a circle. In a match of two the other one is always a diamond, and the screen says "the enemy". With three teams or more each enemy team has a sign, in the order of the table. The sign stands wherever a colour alone would say who it is: on the small map, beside the bars of units and over squads, on vents, on countdowns, in the panel of the teams, on news and in the result.
- Where something belongs to a whole team (a vent, points, a line in the chart) it has the colour of its first player. For your own team that is you.
- A team of one player has the name of his country, a team of several is "Team Star" and so on. When a country plays for two teams the sign stands behind its name.
- **Friend or enemy** never depends on the colour. Enemies have dark slanting bars on hulls and walls, red health bars, diamonds over squads and a dark bar across the roof on the small map. You and your allies have plain marks and green health bars. Every health bar stands on a thin line in the colour of its player.
- **"Me blue, allies green, enemies red"** in Settings, page View, puts these three in place of the chosen colours. It is off at first and works at once, also in the middle of a match. The signs stay. `Sides` asks for it whenever it gives a colour, so nothing has to be told of a change.

## The colours

| Colour | Sign in the same row | On the screen | Paint | Light |
| --- | --- | --- | --- | --- |
| Blue | Circle: your team | `5aa9ee` | `1c56b4` | `2480ff` |
| Red | Diamond: 1st enemy team | `ef6b57` | `b02a1a` | `ff3a1e` |
| Yellow | Triangle | `e9d11a` | `f0e005` | `fff025` |
| Purple | Star | `7b57e6` | `431758` | `5d248c` |
| Mint | Cross | `42e6b5` | `18f1bc` | `19f9bd` |
| Green | Square | `2b6b48` | `398e6a` | `1b5b46` |
| Pink | Hexagon | `cc2979` | `ff75f3` | `e695cf` |
| Brown | Bars | `956709` | `b38221` | `8c3300` |

Colour and sign were one thing once, so the tables below name the colours by the sign in their row. A match that is started without a choice of colours, as tests do, gives them out in this order: you, one player of each enemy team, then the others. Your side gets the cool ones first (blue, mint, green, purple), the others the warm ones (red, yellow, pink, brown): a friend in amber and an enemy in yellow were taken for each other on the small map.

The green for allies of the switch is `6fe08a`, paint `4fd84a`, light `30ff50`. Against the blue and the red beside it the smallest difference for any of the four kinds of eyes is 12, 28 and 18.

They were chosen by a search for the largest smallest difference, with the first two fixed. The difference is CIEDE2000: below 2 nobody sees it, from about 10 on two colours are clearly not the same. For people who do not see all colours the picture was changed as Machado, Oliveira and Fernandes describe (2009, full strength).

The two colours that are most alike:

| Eyes | On the screen | Paint | Light |
| --- | --- | --- | --- |
| All colours | 26 | 26 | 24 |
| Without red (protan) | 13 | 16 | 15 |
| Without green (deutan) | 13 | 16 | 20 |
| Without blue (tritan) | 13 | 16 | 20 |

Paint against the ground, first for eyes that see all colours, then the worst of the four:

| Team | Sand | Grass | Deep water | Shallow water | Snow |
| --- | --- | --- | --- | --- | --- |
| Circle | 52 / 50 | 53 / 21 | 20 / 19 | 16 / 7 | 47 / 42 |
| Diamond | 38 / 25 | 43 / 8 | 44 / 29 | 51 / 34 | 52 / 46 |
| Triangle | 24 / 15 | 35 / 33 | 79 / 75 | 60 / 52 | 33 / 22 |
| Star | 61 / 46 | 59 / 32 | 19 / 9 | 34 / 17 | 71 / 70 |
| Cross | 33 / 14 | 37 / 30 | 72 / 68 | 46 / 38 | 26 / 11 |
| Square | 28 / 11 | 17 / 10 | 37 / 30 | 27 / 11 | 36 / 31 |
| Hexagon | 47 / 17 | 66 / 35 | 53 / 45 | 45 / 25 | 23 / 21 |
| Bars | 15 / 13 | 21 / 10 | 49 / 46 | 44 / 41 | 37 / 36 |

The two smallest ones, 7 and 8, are the blue and the red that were there before. A colour is never the only sign, so a new place on the screen that shows a team needs `Sides.Draw` beside `Sides.Colour`.

## The choice before the match

PLAY has one computer against you, as always. On the set-up each computer has a band, a friend at the left and an enemy at the right: `game/SetupScreen.Players.cs`, and [interface.md](interface.md#the-set-up). What is chosen and saved is in `game/MatchChoice.Seats.cs`.

- Each has a level, a country (or a surprise: a country that nobody else has, for an enemy one of the other union first), a colour, a start place and a side, all in the panel that a press on his band opens. The bands stand below the names of the sides: your team, and the enemies.
- One press sets the usual matches: one against one, all against all, 2 against 2, 4 against 4, you against all, four teams of 2. Only those that fit the map are there.
- A map has as many places as it has starts. A map with two starts has two sides, and two bases fit on each, so it has four places and two teams. With three bases on a side the third one starves: in a test on all five maps, 14 minutes of 3 against 3 on Medium left at least one player on each map without a vent. When a side gets too many, a computer changes to the other side, and the screen says which one.
- There is always somebody to fight against: the last enemy can neither be closed nor become a friend.
- Everything is remembered in `match.cfg`, also places that a smaller map does not use. One press on a usual match forgets those. A match of one against one is exactly the match it was before.
- What nobody chose is decided when the match starts, with allies beside each other. One against one and two against two start near each other: [maps.md](maps.md#which-start-places-a-small-match-gets).
- The levels in the set-up itself change all computers at once. After a win "Play on" makes every enemy one level better and leaves your friends as they are. QUICK MATCH on the first screen plays the same choice again.
- Only big maps can be chosen (`MatchChoice.Open`): those with more than two starts. A new player starts on Storm Coast, and so does one whose saved choice names a small map. What is said here about a map with two sides holds for small maps, which `--map=`, saved matches and tests still know. 

### Your place and your colour

The code is in `game/MatchChoice.Wishes.cs` and `game/SidesScreen.Marks.cs`.

- **Places.** The map has a numbered button for each start place. On the set-up a click takes one for you, and a second click leaves it to chance again. The panel of a computer chooses that of him. A place in the colour of a player is his; a small dark one is free.
- Two never share a place. Whoever takes one that somebody has changes places with him, and the screen says so.
- **Near** are places at most 800 m apart. That is at most 136 seconds for a tank; all others are 157 seconds or more. A dashed line joins them, a red one leads to an enemy at your door, and a line names him. An unfair choice is allowed.
- **Random** is the usual. When nobody has chosen, the pairs and rows of [maps.md](maps.md#which-start-places-a-small-match-gets) are the same as before, with the same seed. When somebody has, one against one and two against two still start near each other: first the even pairs and rows with that place, then any neighbours. In all other matches the rules put the rest beside their allies and far from enemies.
- **Colours.** You have one of the eight, blue at first. A computer has one or leaves it to chance, then the seed gives him one that nobody has. What somebody has cannot be taken.
- **Survival** has your place and your colour. The waves are red, and blue when you are red. A friend starts beside you.
- A place that a map does not have is left to chance there and is back on the next map that has it. The same happens to a colour or place that two would have: you come first, then the computers in their order. Who is sent away forgets both.
- QUICK MATCH, and "Play again" after one against one, use the same choice, and chance decides anew. With more players "Play again" and "Play on" bring the same match again: same countries, same colours, and the places that the set-up had fixed. "Restart match" has exactly the same places and colours.
- In a match both stand in `PlayerSetup` (`Start`, `Colour`), so saves have them. The rules never ask for the colour, and a test proves that it changes nothing.
- **With the keys:** the arrows go from button to button, Enter presses, Esc closes the panel, then the screen.
- For pictures: `--colours=2,0,...` beside `--teams`, `--plain-sides` for the switch, and `PARTS=colours tools/screens.sh FOLDER`. The part `wishes` of the self-test plays all of this.

![Eight players with places and colours](../design/shots/place-and-colour-setup.jpg) ![Chosen colours in a battle and on its small map](../design/shots/place-and-colour-battle.jpg) ![The same with the switch on](../design/shots/place-and-colour-switch.jpg)

## Marks of allies

To show them more than one place, [draw a plan](war-plan.md).

Computer allies can be asked for help, and ask for it. Nobody says a word: no text, no card, no sound. The rules are in [rules.md](rules.md#allies-who-help-each-other), the drawing in `game/AllyMarks.cs`, `game/Minimap.Allies.cs` and `game/AllyPanel.cs`.

The ring around what was asked for is on the ground for six seconds, and on the small map until an ally is on his way there.

- **To ask:** the key ' (can be changed), or the button above the pictures of the allies beside the small map. Then a click on an enemy or on the ground, also on the small map. A press on a picture asks only that ally. The same place again takes it back, and while the click is awaited white broken rings show what was asked. Esc or the right button ends it.
- Every mark has the colour of its player and looks the same on the ground and on the small map:

| Mark | It says |
| --- | --- |
| An open ring, and arrows that run into it from where the army is | I am on my way |
| A closed ring with a flag | I am there |
| Rings that run outwards from an exclamation mark, for half a minute | Come and help me here |

- The picture of an ally has the same sign in its corner.
- **No mark means that he does not come.** The marks are only for what the player has asked for. What computers do for each other shows none.

![Two allies on their way](../design/shots/POINT-33-coming.jpg) ![An ally who is there](../design/shots/POINT-33-there.jpg) ![An ally who asks for help](../design/shots/POINT-33-asks.jpg)

## When a team falls

- With bases, a team that has lost its last building that makes something is out. Its row is struck through.
- **Every defeat is told**, also of one player whose team fights on: a card below the clocks with his flag, green for an enemy with how many are left, red for an ally with who has his units and money now. Several at once wait for each other. A card in the news stays behind it and shows the place. `Battle.Defeated`, drawn in `game/Messages.cs`.
- When you are out and others fight on, you choose: Watch shows the whole map without fog, takes no orders and still lets you change the speed; Leave goes to the first screen. The match counts as lost: see [record.md](record.md).
- The result has all teams, the winner first and then in the order in which they fell, and a line for each in the chart. The line ends where the team fell.

## For builders

- Friend or enemy is a question of the side: `Battle.Side`, `Battle.IsEnemy(unit)`, `Sides.Own`. Whose orders a unit takes, and whose money it was, is a question of the player: `Battle.Player`.
- `Paint.Of(team, player)` puts country and "enemy of the viewer" into the alpha of the colour. The shaders need nothing else.
- `godot --path game -- --skirmish --teams=1v7 --level=Hard --map=practice-eight` starts such a match. `--vents` plays for the vents, `--countries=ID,ID,...` names the countries. The same options work for `tools/look.sh`, with views and with `match`.
- The part `teams` of the self-test plays a match of four teams to its end. The part `players` makes the choice before such a match by mouse and starts it.
