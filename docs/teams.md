# Teams on the screen

How two to eight teams are told apart. The rules of such matches are in [rules.md](rules.md); this page is about `game/Sides.cs` and what uses it.

## Who is who

- Your own team is always blue with a circle. In a match of two the other one is always red with a diamond, and the screen says "the enemy". Such a match looks as it did before there were more teams.
- With three teams or more each enemy has a colour and a sign, in the order of the table. The sign stands wherever a colour alone would say who it is: on the small map, beside the bars of units and over squads, on vents, on countdowns, in the panel of the teams, on news and in the result.
- A team of one player has the name of his country, a team of several is "Team Star" and so on. When a country plays for two teams the sign stands behind its name.
- Enemies have their whole hull in the colour of their team with dark slanting bars, as always. Allies have your white hull and marks in a blue of their own, so that you see whose unit it is.

## The colours

| Team | Sign | On the screen | Paint | Light |
| --- | --- | --- | --- | --- |
| You | Circle | `5aa9ee` | `1c56b4` | `2480ff` |
| 1st enemy | Diamond | `ef6b57` | `b02a1a` | `ff3a1e` |
| 2nd | Triangle | `e9d11a` | `f0e005` | `fff025` |
| 3rd | Star | `7b57e6` | `431758` | `5d248c` |
| 4th | Cross | `42e6b5` | `18f1bc` | `19f9bd` |
| 5th | Square | `2b6b48` | `398e6a` | `1b5b46` |
| 6th | Hexagon | `cc2979` | `ff75f3` | `e695cf` |
| 7th | Bars | `956709` | `b38221` | `8c3300` |

They were chosen by a search for the largest smallest difference, with the first two fixed. The difference is CIEDE2000: below 2 nobody sees it, from about 10 on two colours are clearly not the same. For people who do not see all colours the picture was changed as Machado, Oliveira and Fernandes describe (2009, full strength).

The two teams that are most alike:

| Eyes | On the screen | Paint | Light |
| --- | --- | --- | --- |
| All colours | 26 | 26 | 24 |
| Without red (protan) | 13 | 16 | 15 |
| Without green (deutan) | 13 | 16 | 20 |
| Without blue (tritan) | 13 | 16 | 20 |

Paint against the ground, first for eyes that see all colours, then the worst of the four:

| Team | Sand | Grass | Deep water | Shallow water | Snow |
| --- | --- | --- | --- | --- | --- |
| You | 52 / 50 | 53 / 21 | 20 / 19 | 16 / 7 | 47 / 42 |
| Diamond | 38 / 25 | 43 / 8 | 44 / 29 | 51 / 34 | 52 / 46 |
| Triangle | 24 / 15 | 35 / 33 | 79 / 75 | 60 / 52 | 33 / 22 |
| Star | 61 / 46 | 59 / 32 | 19 / 9 | 34 / 17 | 71 / 70 |
| Cross | 33 / 14 | 37 / 30 | 72 / 68 | 46 / 38 | 26 / 11 |
| Square | 28 / 11 | 17 / 10 | 37 / 30 | 27 / 11 | 36 / 31 |
| Hexagon | 47 / 17 | 66 / 35 | 53 / 45 | 45 / 25 | 23 / 21 |
| Bars | 15 / 13 | 21 / 10 | 49 / 46 | 44 / 41 | 37 / 36 |

The two smallest ones, 7 and 8, are the blue and the red that were there before. A colour is never the only sign, so a new place on the screen that shows a team needs `Sides.Draw` beside `Sides.Colour`.

## When a team falls

- With bases, a team that has lost its last building that makes something is out. Everybody gets a message with its sign and name, and its row is struck through.
- When you are out and others fight on, you choose: Watch shows the whole map without fog, takes no orders and still lets you change the speed; Leave goes to the first screen. The match counts as lost: see [record.md](record.md).
- The result has all teams, the winner first and then in the order in which they fell, and a line for each in the chart. The line ends where the team fell.

## For builders

- Friend or enemy is a question of the side: `Battle.Side`, `Battle.IsEnemy(unit)`, `Sides.Own`. Whose orders a unit takes, and whose money it was, is a question of the player: `Battle.Player`.
- `Paint.Of(team, player)` puts country and "enemy of the viewer" into the alpha of the colour. The shaders need nothing else.
- `godot --path game -- --skirmish --teams=1v7 --level=Hard --map=practice-eight` starts such a match. `--vents` plays for the vents, `--countries=ID,ID,...` names the countries. The same options work for `tools/look.sh`, with views and with `match`.
- The part `teams` of the self-test plays a match of four teams to its end.
