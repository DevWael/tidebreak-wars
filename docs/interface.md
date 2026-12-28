# The screens as one piece

How the menus and the battle screen hang together, what was decided for it, and how to keep it so. How they are judged: [ui-review.md](ui-review.md). Words: [wording.md](wording.md).

## The ways

| From the start of the program to | Clicks |
| --- | --- |
| The match that was left | 1: CONTINUE |
| The same choice as last time | 1: QUICK MATCH |
| A match of one's own | 2: PLAY, START. Each change in the set-up is one more |
| A mission | 2: the card, START MISSION |
| The war for the coast | 1 to the map |
| The challenge of the day | 2: the card, PLAY |

## The first screen

`game/HomeScreen.cs`, the cards in `game/HomeCards.cs`.

- **At the left the way into a match,** and nothing else is golden there. Below it, small, what was played: saved matches, replays, the record.
- **Below three large doors with pictures:** the next mission with the face of who gives it, the map of the war for the coast, the map of the day. They make curious without a word. Each opens its page. The card of the war has a line of the colours of all powers once a war is going on.
- **Above at the right what is not play:** language, help, settings, quit. The credits stand beside the version.
- **The middle stays free** for the picture, and for the film when it is drawn.
- Gone: the strip with the four phases of the sea. It only explained. The key "Play today", which started a match straight from the first screen: all three doors do the same now, they open a page.
- `assets/menu/coast.webp` is a picture of the real map: `--coast=FOLDER --coast-at=day,0`, cut to 1360 x 660 from (330, 125). Make it again when the coast changes.

## The set-up

`game/SetupScreen.cs`, `.Players.cs`, `.Survival.cs`, `.Map.cs`, `.Coast.cs`, `.Fields.cs`. Everything in one view, from left to right: **you**, **the map**, **who plays**.

- **The kind of match** stands in the head: with bases, king of the harbour, survival, vents only. It was in two places before.
- **You:** the unit that only this country has, the commander, colour, country, what it is good and bad at.
- **The map** is as large as there is room. A click on a number takes that place, a second click gives it back to chance. The names of the countries stand at their places.
- **New coast** is the first of the maps: [new-coast.md](new-coast.md). Its number and the key for another one stand in the line of its name, and only there. While it is drawn a line goes over an empty chart, without a word, and everything else can be chosen meanwhile.
- **Who plays:** one level for all, the usual matches, and a row for each computer: country, level, colour, place, team, and a cross to take it out. With one computer the row has no level and no team, because the row above says it. "One more" adds one.
- **Below** the faces of the commanders one will meet. A single enemy left to chance is one of five.
- **Rules** has the rest behind one key. Beside the key stands only what is not as usual. When that is too much for the line, only the signs stay, and START never moves.
- A computer is called by its country everywhere on this screen. One left to chance is "Computer 3" in its row, on the map and in every note, and two of the same country have their number too. A single one left to chance is "Surprise".
- While the settings give every side a fixed colour, the own colour cannot be pressed.
- Gone: the window "Who plays, and where?", the window for the ally in survival, the line with seven rules, "8 teams" on every map, the sentence about the map, the legend.

## One hand

- **Back** is always at the lower left, 170 x 56, and Esc does the same. The war for the coast has it there too now. The main key is golden and always at the lower right of what it belongs to.
- **The pages of a screen** stand in the head at the right: `Menu.Head(body)`. So do the kinds of match.
- **Large pictures** have a thin steel edge and brass corners; under the mouse the edge gets golden and the picture comes a little closer (0.2 s).
- A new page takes `Menu.Screen`, `Menu.Head`, `Menu.Panel` and `Menu.Key`, and needs no sizes of its own.

## The battle screen

Only things were taken away:

- The tide clock is a quarter lower. It said the phase twice: in large letters, and among four names.
- "No crossing" stands once above a page of the build menu. The pictures have a small sign.
- The card of an ability has its name, whether it is ready, and the switch. What it does is in the card under the mouse.
- "Nothing in production" is an empty place.
- The strip "Left-click: build here" goes with the hints of the first match, when somebody switches them off. What a strike would hit, and sea legs, stay.
- The keys for orders and stances have a larger sign and the key, and no name. The name is in the card under the mouse.
- Advice at the pointer is red only when something would be lost. Ships that would wait for deep water, and vehicles that would wait for dry ground, are amber.
- Prices that are too high are grey. Red is for danger.
