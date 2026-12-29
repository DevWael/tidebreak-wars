# The screens as one piece

How the menus and the battle screen hang together, what was decided for it, and how to keep it so. How they are judged: [ui-review.md](ui-review.md). Words: [wording.md](wording.md).

## The ways

| From the start of the program to | Clicks |
| --- | --- |
| The match that was left | 1: CONTINUE |
| The same choice as last time | 1: QUICK MATCH |
| A match of one's own | 2: PLAY, START. Each change in the set-up is one more |
| A mission | 2: the card, START |
| The war for the coast | 1 to the map |
| The challenge of the day | 2: the card, START |

## The first screen

`game/HomeScreen.cs`, the cards in `game/HomeCards.cs`.

- **At the left the way into a match,** and nothing else is golden there. Below it, small, YOUR MATCHES: saved matches, replays, record and medals are four pages of one screen.
- **Below four large doors with pictures:** the next mission with the face of who gives it, the map of the war for the coast, the rivals with the one who wants a revenge, the map of the day. They make curious without a word. Each opens its page. The card of the war has a line of the colours of all powers once a war is going on.
- **Above at the right what is not play:** the globe of the languages, the armoury, settings, quit. How to play and the credits stand at the foot.
- **Who has never played** has only PLAY, QUICK MATCH and MORE. PLAY begins The Mount at once, MORE brings all of this page. After the first match it is as above: [first-hour.md](first-hour.md).
- **The middle stays free** for the picture, and for the film when it is drawn.
- Gone: the strip with the four phases of the sea. It only explained. The key "Play today", which started a match straight from the first screen: all doors do the same now, they open a page.
- `assets/menu/coast.webp` is a picture of the real map: `--coast=FOLDER --coast-at=day,0`, cut to 1360 x 660 from (330, 125). Make it again when the coast changes.

## Your matches

`game/KeptPages.cs`. Saved matches, replays, the record and the medals are four pages of one screen: `SavesScreen`, `ReplaysScreen` and `RecordScreen` share the row of keys in the head, and `Main.ShowKept` shows the other one. The key on the first screen opens the page that was open last. From the pause of a match the row is not there.

- The panel beside a list says only what the lit row does not: the picture, the kind of match, the enemy. Why a file cannot be opened stands in its row, and only there.
- The record keeps four large facts. All else is in the table.
- A medal is its picture and its name. What it is for stands below, for the one under the mouse or the one that is chosen.

## The set-up

`game/SetupScreen.cs`, `.Players.cs`, `.Survival.cs`, `.Map.cs`, `.Coast.cs`, `.Fields.cs`. Everything in one view, from left to right: **you**, **the map**, **who plays**.

- **Who is new has a short page:** the own country, the coasts, the level, the usual teams, START. MORE turns it into the page described here, for good, and keeps what was chosen. Who began before there was a short page never sees it. It is kept in `setup.cfg`, not beside the choice of match, because a saved choice ends the easier first match. 56 keys are 23, 78 words are 40.
- **The kind of match** stands in the head: with bases, king of the harbour, survival, vents only. It was in two places before.
- **You:** one picture with the unit that only this country has, the commander and the flag. A press opens the ten countries. Below it the weapon, what it is good and bad at, and a disc for the colour and the start place.
- **The map** is as large as there is room. A click on a number takes that place, a second click gives it back to chance. The places have the colours of who has them. The names, the vents and the lines between near places come when the mouse is on the map; an enemy at the door is always marked.
- **Own coast** stands beside it: what the player has drawn himself, [own-coast.md](own-coast.md). COASTS and DRAW lie on the picture of the map, and only while such a coast is chosen.
- **New coast** is the first of the maps: [new-coast.md](new-coast.md). Its number and the key for another one stand in the line of its name, and only there. While it is drawn a line goes over an empty chart, without a word, and everything else can be chosen meanwhile.
- **Who plays:** one level for all, the usual matches, and a row for each computer: face with flag, level, one disc for colour and place, team, and a cross to take it out. A single enemy is one large picture, like the own country at the other side. "One more" adds one.
- Who is left to chance is a die, never the face of somebody who may not come.
- **Rules** has the rest behind one key. Beside the key stands only what is not as usual. When that is too much for the line, only the signs stay, and START never moves.
- A computer is called by its country everywhere on this screen. One left to chance is "Computer 3" in its row, on the map and in every note, and two of the same country have their number too. A single one left to chance is "Surprise".
- While the settings give every side a fixed colour, the own colour cannot be pressed.

![](../design/shots/set-up-short-en.jpg)

- Gone: the window "Who plays, and where?", the window for the ally in survival, the line with seven rules, "8 teams" on every map, the sentence about the map, the legend.

## The table of a match together

`game/TogetherScreen*.cs`. The kinds of match stand in the head, with the words and the order of the set-up, then mission, tournament and sharp battle. A kind that the people at the table cannot play is not there, and a guest sees only the one that is chosen. Everybody stands there once: face with flag, name, cups of tonight, ready or level, one disc for colour and start place (`ChoiceScreen.Disc.cs`), team. The map has the discs without names. Beside START stands only what no row says.

## One hand

- **Back** is always at the lower left, 170 x 56, and Esc does the same. The war for the coast has it there too now. The main key is golden and always at the lower right of what it belongs to.
- **The pages of a screen** stand in the head at the right: `Menu.Head(body)`. So do the kinds of match.
- **Large pictures** have a thin steel edge and steel corners; under the mouse the edge gets golden and the picture comes a little closer (0.2 s).
- A new page takes `Menu.Screen`, `Menu.Head`, `Menu.Panel` and `Menu.Key`, and needs no sizes of its own.

## The battle screen

Looked at in a late match: a base of 40 buildings, 60 units, powers, upgrades and a giant, by day and at night (`PARTS="late-base,late-army,late-giant" tools/screens.sh FOLDER 1728x1117`, and the same names with `-night`). Fewer and larger things:

### One alarm at a time

All that calls has a rank in one place, `game/Alarms.cs`. **Only the first has colour and moves.** The others stand still and grey: they can be read and pressed, voices and sounds are as they were, and the next one takes the colour when the first is over. A new part that wants to warn asks `Hud.Alarms.Lights(kind)` and has no red of its own.

| Rank | What | Where | Why there |
| --- | --- | --- | --- |
| 1 | A big weapon is on its way | the strip below the clock | It can end the match in seconds |
| 2 | An enemy weapon is ready | the plate at the end of the clock | It can end the match at any moment |
| 3 | An enemy has nearly held the harbour long enough | the strip of the harbour | It ends the match |
| 4 | The own base is attacked, taken or hacked | ring on the small map, tabs of the groups | Without a base the match is lost |
| 5 | An enemy weapon is ready in less than a minute | as 2 | There is still time to act |
| 6 | The sea takes vehicles or leaves ships dry | the clock, with sign, number and words | Units are lost for certain |
| 7 | Rockfall, volcano and so on begin soon | the sign beside the clock | One can still leave |
| 8 | Units, trucks, vents or places are attacked | as 4 | Units may be lost |
| 9 | The sea turns in half a minute | the time in the clock | Nobody is in danger yet |
| 10 | Too little power | the number and the bar | It slows down, and it can last long |
| 11 | No money, work stands still | the number and the words | as 10 |
| 12 | Bad weather in ten seconds | the sign beside the clock | It costs nothing |

- **An attack is news for 7 seconds.** When it goes on, its ring stays on the small map, grey, and the next alarm has its turn. Else a long fight would hide the sea.
- What is no alarm does not move either: a building that is ready, a choice of powers, a vent that is fought for.
- `--only=alarms` makes four of them at once and ends them one by one.

### What stands where

- **At the right one piece of steel** (`SteelConsole`): time and speed, the small map, money, power and army, the pages, the tools, the cards. It ends below the last card. The star of the powers stands on its ear.
- **Cards:** up to eight in two columns, large; nine to twelve in three, all seen at once with their whole names. Only a page with more than twelve has leaves: a key "1/2" beside its name, or the wheel over the menu. What is made on the other leaf shows at that key.
- **At the top the clock:** the phase, what comes next and when, and the height of the water with a disc on it. A press on the warning shows the first of those in danger. At its end, as high as it, the face of whoever has a big weapon, its sign and the time.
- **At the lower left the units**, only as wide as what they have to say.
- **Circles on the ground** are only there for what is chosen or under the mouse: ranges, shields, heaps of wrecks, the borders of vents and places, the badges of the own soldiers. A shield also shows itself when it is hit, and a border while somebody takes the vent. The rings of enemy traps, cold and mines stay: they warn of a loss.
- **Names of vents and places** come under the mouse and with Alt, and for five seconds when the owner changes.
- **Three quarters of the screen are open ground** at 1600 x 900 in the busiest moment: `Hud.Covered`, checked by `--only=alarms`. `PARTS=late-army tools/screens.sh` prints it.

### The parts

- **Red is for the enemy, for what is lost, and for a price that is too high.** What only waits is amber.
- **Over the units** one bar on one dark ground, for friend and enemy. No group number, and the rank only when up to eight units are selected or at the mouse. Who stands under or behind a giant has no bar over its body, and the bar of a giant never goes behind the panels at the top.
- **At the mouse** losses each have their line. Of all others there is one for vehicles and one for ships: when the last is there, and beside a wave how long it stands before the sea. A short wait, and a place that floods much later, are only told with Shift.
- **The small map** has a small disc for each vent that somebody holds. Only a free one is large. The own base is one quiet ground, own units in a crowd share a few marks, and the enemies lie on top and are larger.
- **Money, power, army:** one number for the power, what is left or what is missing. The bar below it says how much is used.
- **Chosen is blue** everywhere: the page, the tool, the stance, the group, the leading unit. Green is only for a building that is ready to be placed, gold for the one main thing or a warning.
- **What is made on other pages** is on their tabs: a thin bar at the foot, and how many when there are more than one. A tab with a building that is ready is green with a tick, and one press on it opens the page and takes the building up. A right-click on a picture cancels.
- **A picture in the build menu** stands on a solid strip with its name. Each number has one place: at the lower right the price, or the time while it is made; at the upper left how many. The progress is a thin bar at the very edge below. Locked: a dim picture and a lock; what is missing stands in the card under the mouse. A giant that stands says BUILT, an upgrade DONE. All names of a page have one size.
- **The upgrades of a page** leave it together, with the last one. Until then each keeps its place and says DONE, and no other picture ever moves for it.
- **Orders:** attack-move, stop, retreat and the stance, each with its name. The key "+" opens all others right above it, beside the mouse, and that is remembered. The keyboard has every order all the time.
- **The letters of the shortcuts** are away at rest. All of a panel are there while the mouse is on it, the one under the mouse brightest, and all on the screen while Alt is held. With a controller in the hand there are none.
- **Pages** have a sign, and the name of the open one stands above its pictures. **Wall, repair and sell** are keys with a sign and a word below the tabs.
- **Powers:** at rest one key with a star and the points. It is blue when a power can be used, and says CHOOSE when one can be taken. A press, or Alt + O, opens the column with all of them, and it stays as it was left. While Alt + O is held, the numbers choose.
- **The unit card** has up to nine kinds of units, and a key for the next ones. Once somebody is hurt there is one bar for all of its kind; under the mouse a part for each. What they have been given stands in the card under the mouse, and so do the facts of a single unit that have no room in letters of 18.
- **Health** is green, yellow, and deep orange for who is hardly alive. Red bars are the enemy.
- **Fields on the ground** are only a thin edge, and not green: green is for what is selected.
- The tide clock says the phase once. The card of an ability has its name, whether it is ready, and the switch.
- The strip "Left-click: build here" goes with the hints of the first match, when somebody switches them off. What a strike would hit, and sea legs, stay.
