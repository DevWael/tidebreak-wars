# The design system

Every page is built from a few parts, and every part is made once: `game/Kit.cs` has the steps and the colours, `game/Menu.cs` and `game/Menu.Parts.cs` the parts. `--preview=parts` shows all of them in all states in one picture, and `PARTS=parts-battle tools/screens.sh FOLDER` those of the battle, cut out of a real match. No page has a size, a gap or a colour of its own.

## Steps

| | Steps | Use |
| --- | --- | --- |
| Letters | 18, 22, 28, 36, 44 | quiet facts; words, values and keys; headings of panels and golden keys; names of windows; names of pages |
| Keys | 44, 56, 68 high | a choice, a tab; a key of the foot; the key that begins |
| Gaps | 4, 8, 12, 16, 24, 32 | one unit and its multiples. The largest letters take the smaller of two |

On the field of a battle 16 is allowed too (`Kit.Mark`), at units and places. In the panels, the orders, the groups and the clock 18 is the smallest.

`Menu.Words`, `Key`, `Row` and `Column` take the nearest step by themselves, so nothing else can get on a page. A longer language makes letters smaller only where they have no room.

## Colours, by what they mean

| Colour | Means |
| --- | --- |
| Light blue, blue ground, a light line at the foot | **chosen**, everywhere: tab, choice, tile, flag, day, stance |
| Gold | **the one main key** of a page, and money |
| A small dot before a name | **not as usual**: a changed rule or setting. Its value stays white |
| Green | ready, won, my side |
| Red | the enemy, lost, it ends something |
| White, quiet blue-grey | words, words that can wait |
| Steel | corners, edges and lines that only hold something. Never gold |

## Parts

| Part | Rule |
| --- | --- |
| Pointed at | Under the mouse only a lighter ground, without a frame (`Look.Pointed` over a picture). The white frame around it belongs to the controller alone (`Menu.Outline`). Never blue, that is chosen |
| Golden key | One on a page, at the lower right of the foot, also in a window. Its letters keep room at both sides. While it cannot be pressed it is dark and says why |
| Key | Capitals: it does something. One that ends something is red, and darker red while it is pressed, never blue |
| Choice, tab | Normal letters: one of them is lit |
| Switch | Of two: everything that is on or off. Never two keys, never arrows |
| Field with a list (`Menu.Pick`) | One of more than two, beside a name: what is chosen stands there, a press opens all of them. The same in the rules, in the settings and above the coast. There are no values between two arrows |
| Keys beside each other (`Menu.Choice`) | One of a few that are the main thing of their page or of an open panel: the quality, the level in the panel of a player, the pages of a screen |
| Rule | A picture that shows what is chosen, a name, a switch or a field with a list. Not as usual: a dot before the name |
| Setting | A name and its control in one line, thin lines between them, no frames. A group has more room above its name than below it, and its name never lies on its first line. The names begin at the edge of their heading, the dot hangs before it, and the control is near its name: the panel is only as wide as that needs and ends below its last line. Only the controls fill the page, with their picture. At most about eleven lines on a page. Not as usual: a dot before the name |
| Foot | Steel from edge to edge on every page (`SlabFoot.Under`, `SlabFoot.On`). BACK stands first, then the quiet keys, all in one form (`SlabFoot.Small`): sign, then word, no frame, a thin line between them. What ends something has red words. Only where the page has a main key does the steel rise at the lower right |
| Band of a player | Face, flag with name, below them disc and level, always in the same columns, with one enemy and with seven. The whole band is one key and opens one panel with all that can be chosen (`SidesScreen.Panel.cs`). Behind the name stands the arrow of the coast name, only where a press opens something. While its panel is open a blue edge goes around all of it |
| Side | A name above its bands: green YOUR TEAM, red ENEMIES. Only enemy teams of several have a number: TEAM 2. No signs |
| Fact that can be copied | A flat field with a small sign at its end. It does not look like a key |
| Disc | Colour and start place in one, as on the map. What is left to chance is always the same sign: a question mark in a ring, which has the colour when that one is known |
| Text of several lines | Never one word alone on the last line: `Look.Together` |
| Tile with a picture | The name lies on the picture. One size of letters for all of them |
| Panel | Plain steel without a pattern, also its corners: `Kit.Corner`, 5f7d8c. Its heading is white. Panels beside each other are equally high |
| Map | Its frame is the same for every coast and on every page before a match. Where it has another shape it goes on inside the frame, darker and out of focus |
| Kinds of match | The first row of the rules. Which one it is stands below the word RULES |
| Window | Name, a line, the parts, the foot. What is behind it is almost dark |

## The climb

Measures and weights were written before anything was changed. Judges are fresh in every round, look at the same pages and know no earlier score.

| Measure | Weight | Start | Round 1 | Round 2 | Round 3 | 0.22 | Round 5 | Round 6 | Round 7 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Hierarchy | 16 | 72, 72 | 76, 74 | 79, 78 | 78, 80 | 82, 80 | 84, 82 | 84, 76 | 83, 80 |
| One look for one thing | 16 | 64, 66 | 72, 70 | 76, 76 | 76, 76 | 72, 72 | 80, 74 | 80, 78 | 82, 79 |
| Calm | 14 | 58, 58 | 68, 64 | 72, 68 | 70, 70 | 74, 74 | 78, 77 | 82, 73 | 81, 76 |
| Understood without help | 14 | 62, 64 | 70, 66 | 72, 74 | 72, 75 | 72, 73 | 78, 74 | 80, 72 | 76, 75 |
| Alignment and rhythm | 10 | 66, 68 | 74, 72 | 77, 76 | 78, 78 | 76, 74 | 82, 77 | 81, 79 | 80, 78 |
| Readable | 10 | 64, 66 | 72, 70 | 75, 74 | 74, 74 | 78, 76 | 80, 76 | 80, 74 | 79, 77 |
| Beauty and character | 10 | 76, 76 | 77, 78 | 81, 80 | 82, 82 | 84, 84 | 86, 84 | 84, 82 | 84, 83 |
| States | 4 | 70, 70 | 74, 72 | 79, 76 | 79, 76 | 76, 76 | 80, 76 | 83, 78 | 80, 80 |
| Right to left, largest letters | 6 | 74, 72 | 80, 80 | 83, 82 | 84, 84 | 84, 84 | 88, 84 | 87, 84 | 86, 84 |
| **Mean** | 100 | **66.4, 67.3** | **73.1, 70.9** | **76.4, 75.5** | **76.1, 76.7** | **77.0, 76.4** | **81.4, 77.9** | **82.0, 76.6** | **81.0, 78.6** |

**Round 1** changed: the steps and parts; the rules as ten rows with pictures; teams and level of seven computers as two fields; one size of names on tiles; gameplay in two columns without a picture; both portraits on the loading page; the end in one column; blue for everything that is chosen, also in the battle.

**Round 2** changed: one plate for each row, with its arrows only under the mouse; the player as the first row; shields and shapes for the teams and no numbers; ten flags with names; a locked START that says why; in the battle small signs for powers that wait, letters of the shortcuts only under the mouse, one fixed place for price, count and time, locked cards with their own name; one switch for all.

**Round 3** changed: rows below the names of the sides, no shields; panels beside each other equally high; own coast at the friends' table; the walking island in the same form; steel corners; no pattern on the panels of the battle; the powers behind one star; no strip for the queue; the bar at the foot of a card; words for wall, repair, sell and feedback; dim letters for the shortcuts, bright with Alt.

It brought half a point (75.9 to 76.4), so the climb ends here. The picture of the busy battle shows another moment than in round 2, a base below a giant instead of open grass, and is fuller for that reason too.

After the judges, and not judged: quiet arrows in a row show what can be pressed and fill the empty strip at its end; one bar of health for each type, its parts under the mouse; a green or red edge around the discs at the friends' table too.

**What is missing.** 88 was not reached, and 95 is further away. Named by both judges of round 3, the heaviest first:
- (Built in 0.22: [interface.md](interface.md#one-alarm-at-a-time).) The busy battle: too many alarms at once. One red thing at a time, the clock of the enemy weapon inside the sea bar, the small pictures of powers behind the star, rings on the field only for whom the mouse points at.
- The letters of the shortcuts were too dim to read. Decided after the round: none at rest, all of a panel while the mouse is on it.
- The set-up has three full panels of one weight. Large only what is chosen, the flags and coasts behind a press. That is one press more, so it needs a decision.
- Small narrow letters on the build cards. Larger ones need a wider menu.
- Ready and chosen both sit on one tab, with a tick that means chosen elsewhere.
- The end of a match: medal, record and chart weigh the same.

## 0.22: bold, and fewer things

Polish was at its end at 76. So two really different versions of three pages were drawn as pictures, and two fresh judges chose (design/shots/drafts-0.22.jpg, version 1 at the left).

| Page | Now | 1, the war table | 2, two commanders | Built |
| --- | --- | --- | --- | --- |
| First screen | 72, 72 | **84, 87** | 70, 74 | 1 |
| Set-up | 56, 62 | 74, 81 | **79, 82** | 2 |
| Busy battle | 54, 59 | **75**, 77 | 70, **78** | 1, with the large coloured cards and the open ground of 2 |

These numbers are for drafts and are not on the scale of the climb above. All three pages take one frame: one cut piece of steel (`Slab`, `SlabFoot`) and the golden key in one size at the lower right.

The judges would give 90 for this:
- **First screen:** one giant alone in the light, a clean dark ground behind all the words, what is chosen shown with its second line, three keys at the foot, the Arabic page as good.
- **Set-up:** a stranger points to himself, his friends and his enemies in two seconds; one bright face and seven quiet ones, all whole; straight columns; nothing touches a face, also in Arabic and with the largest letters.
- **Battle:** three quarters of the screen open ground; six to eight large cards, colour means it can be built, every unit one step away; one red alarm at a time that can be read from a sofa; a sea clock that says what it counts to; the same at 1280 x 720.

**Built and judged** (the pages of the climb again, two fresh judges, the same measures; column 0.22 of the table above). The whole went from 76.4 to 76.7, so the round stopped there. Each page alone:

| Page | Points |
| --- | --- |
| First screen, with a picture of its film | 85, 82 |
| Rules | 84, 86 |
| End of a match | 82, 79 |
| Settings, gameplay | 78, 78 |
| Set-up | 77, 76 |
| Play together | 72, 73 |
| Busy battle | 69, 70 |

Hierarchy and beauty rose, "one look for one thing" fell from 76 to 72: the set-up is new and PLAY TOGETHER beside it is old, so rows, kinds of match and coasts exist twice. The weakest page counts, and that is the busy battle.

What both judges want to see for 90, the heaviest first:
1. The busy battle: at most three things that call, health bars only on what is chosen or was just hit, the star and the clock of the enemy weapon folded into less.
2. Set-up and PLAY TOGETHER from the same row, the same choice of the kind and the same choice of the coast.
3. A row is one press that opens one panel (country, level, colour, side). At rest no small arrows: they were put there in round 3 because two judges could not see what can be pressed, and are now about thirty.
4. One sign each: blue is chosen, the green word is ready and no tick, gold is only the main key, a small dot is changed.
5. The first screen without edges of the dark ground and without glow around letters; the set-up with only the places that can be used.

## Round 5: one page before a match, and a calm battle

All five were built, on all pages, and also joined in 0.22 (design/shots/round-5-0.22.jpg). Two fresh judges, the same pages and measures: 76.7 became 79.7.

| Page | Before | Now |
| --- | --- | --- |
| First screen, with a picture of its film | 85, 82 | 87, 83 |
| Rules | 84, 86 | 86, 82 |
| Set-up for eight | - | 84, 81 |
| Settings, gameplay | 78, 78 | 83, 78 |
| Set-up | 77, 76 | 81, 79 |
| Placing a building | - | 84, 76 |
| End of a match | 82, 79 | 80, 77 |
| Play together | 72, 73 | 79, 76 |
| Busy battle | 69, 70 | 75, 68 |

The battle did not get slower: before and after in turn on a quiet computer, five runs each, the scripts of a picture took 3.99 ms and 4.03 ms in the middle (`--weigh=fight`, Storm Coast, without a graphics card).

What both judges still name, the heaviest first:
1. The busy battle: blue frames on two keys in one row of tabs (the open tab and the star), names and sentences that lie on the field, small names and prices on the cards.
2. The quiet keys at the foot have two forms: bare letters on pages with a main key, a frame in the settings and at the end of a match.
3. The end of a match tells the result four times and shows the flag of the enemy twice.
4. A locked card says that it is locked, but not what opens it.
5. QUICK MATCH beside PLAY: it is not clear at once which one starts what.
6. Discs without a number, and one size of free places here and another there.

## Round 6: more of the same parts, and a quiet field

All six were repaired (design/shots/round-6-0.23.jpg): one blue tab, a star that never moves, nothing written on the field at rest, one size of cards, what opens a locked card, one form of the quiet keys of the foot, each fact once at the end of a match, PLAY TOGETHER from the parts of the set-up, one sign for chance. Two fresh judges, the same pages and measures: 79.3 after 79.7. **As a whole that is no step forward**: the two judges lie 5.4 apart, more than any change between the rounds. Most single pages went up.

| Page | Round 5 | Round 6 |
| --- | --- | --- |
| First screen, with a picture of its film | 87, 83 | 88, 86 |
| Rules | 86, 82 | 87, 84 |
| Set-up for eight | 84, 81 | 85, 82 |
| Settings, gameplay | 83, 78 | 81, 78 |
| Set-up | 81, 79 | 83, 80 |
| Placing a building | 84, 76 | 82, 77 |
| End of a match | 80, 77 | 83, 80 |
| Play together | 79, 76 | 82, 79 |
| Busy battle | 75, 68 | 76, 68 |

What both judges still name, the heaviest first:
1. The busy battle: the chosen army cannot be found in the field, and the marks on the small map lie on top of each other.
2. The small second picture on a locked card is a riddle. It should be name and lock, and large at the mouse what opens it.
3. WITH BASES looks like a key and is a rule: its place is RULES.
4. The names of the players stand in other columns with one enemy than with four, and the level is said twice.
5. Settings: twenty rows of one weight, and each heading sticks to its first row.
6. End of a match: medal, record and curve weigh the same.
7. Too many forms for choosing one of several.

## Round 7: what both judges had named

Repaired (design/shots/round-7-0.23.jpg): locked cards are picture, name and lock; the small map has one mark for units that stand together; the chosen army is white there, has clear rings in the field, and a press on its picture leads to it; the kind of match is in RULES; one block for a player at every size of the teams; one frame for the coast; settings on two shorter pages; the medal is the one large thing at the end. Also from people who played: START works with a list open, friends get cool colours and enemies warm ones, a match one level lower after a defeat. Two fresh judges, the same pages and measures: 79.8.

| Page | Round 6 | Round 7 |
| --- | --- | --- |
| First screen, with a picture of its film | 88, 86 | 86, 84 |
| Rules | 87, 84 | 84, 82 |
| Set-up for eight | 85, 82 | 84, 83 |
| Settings, gameplay | 81, 78 | 81, 78 |
| Set-up | 83, 80 | 80, 80 |
| Placing a building | 82, 77 | 80, 79 |
| End of a match | 83, 80 | 81, 81 |
| Play together | 82, 79 | 84, 81 |
| Busy battle | 76, 68 | 74, 69 |
| Busy battle, the chosen army in view (not counted) | - | 77, 74 |

**The measure has come to its end.** Three rounds gave 79.7, 79.3 and 79.8. The first screen, unchanged since round 6, went down by two, and the two judges of one round lie 2.4 to 5.4 apart: that much is chance. What was named is gone each time, and other things are named instead. What is left is mostly a choice between two wishes, and no fault:
1. All units of a page one click away with their name, or a calm panel. Both judges want fewer cards.
2. No lines that explain, or signs that a stranger understands. Both judges want a word beside the star, the rocket clock and the "+".
3. QUICK MATCH and PLAY, or one way to begin.
4. A locked card with the name of what is missing (round 7), or without it (round 6).

So the next step is not one more round of the same, but people who play (docs/player.md): what costs a player the match counts more than what looks untidy.

## What evenings of playing found, for 0.25

- **A card keeps its place.** In a first match only what can be built is on the menu, and new cards came between the old ones: a press for the flak tower bought another building. Now a new card stands behind those that are there, and none goes again, also not when the hints end (`Battle.Offered`). The numbers of the keys count the same cards; in a first match they counted the hidden ones too. A save knows the order. Upgrades stay behind all units.
- **A weapon beside the clock has the flag of its owner**, green round it for a friend, red for an enemy. The card of an extractor has a red sign at its upper right while no vent is free for it.
- **A press in the last quarter of the work, at least four seconds** (two until the second stranger) takes up what comes: its card is lit from then on, and however often it is pressed, nothing more is ordered: on every page, and also when more of it wait. It was so only for the buildings of the base, and only for a single one.
- **"Your matches" stands where MORE was**, and ARMOURY behind it. The page that says "Armoury" while it is prepared has a way back, by key and by Esc. The last part, when the hall itself is built, holds the picture for a moment and cannot be left.
- **Own units that fall out of sight** make the small map beat at their place for three seconds. The news was there before, but the map draws one ring for all news, and it went to whatever came later; the narrator tells of a loss only once in two minutes. No new sound, no card.
- **"+148" stays what is earned.** Repairs are paid bit by bit, and so is everything that is built. A number without the repairs but with the rest would be neither what comes in nor what is left, and one with all of it would jump with every order.
- **The card of a region never reaches the golden key.** GIVE UP stands in the foot beside NEW WAR, red, because the battle counts as lost. On a low page the face and the land are smaller, and if that is not enough the picture of the land goes; no word does. `Fits` in the self-test finds any card over or under the golden key, on every page.
