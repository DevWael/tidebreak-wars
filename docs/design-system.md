# The design system

Every page is built from a few parts, and every part is made once: `game/Kit.cs` has the steps and the colours, `game/Menu.cs` and `game/Menu.Parts.cs` the parts. `--preview=parts` shows all of them in all states in one picture. No page has a size, a gap or a colour of its own.

## Steps

| | Steps | Use |
| --- | --- | --- |
| Letters | 18, 22, 28, 36, 44 | quiet facts; words, values and keys; headings of panels and golden keys; names of windows; names of pages |
| Keys | 44, 56, 68 high | a choice, a tab; a key of the foot; the key that begins |
| Gaps | 4, 8, 12, 16, 24, 32 | one unit and its multiples. The largest letters take the smaller of two |

On the battle screen 16 is allowed too (`Kit.Mark`): at units and places, and for the letter of a shortcut.

`Menu.Words`, `Key`, `Row` and `Column` take the nearest step by themselves, so nothing else can get on a page. A longer language makes letters smaller only where they have no room.

## Colours, by what they mean

| Colour | Means |
| --- | --- |
| Light blue, blue ground, a light line at the foot | **chosen**, everywhere: tab, choice, tile, flag, day, stance |
| Gold | **the one main key** of a page, and **not as usual**: a changed rule |
| Green | ready, won, my side |
| Red | the enemy, lost, it ends something |
| White, quiet blue-grey | words, words that can wait |
| Steel | corners, edges and lines that only hold something. Never gold |

## Parts

| Part | Rule |
| --- | --- |
| Golden key | One on a page, at the lower right of the foot, also in a window. While it cannot be pressed it is dark and says why |
| Key | Capitals: it does something |
| Choice, tab | Normal letters: one of them is lit |
| Switch | Everything that is on or off. Never two keys, never arrows |
| Stepper | A value between two arrows. A press on the value goes on |
| Field with a list | Many values, or little room: only what is chosen stands there |
| Rule | A picture that shows what is chosen, a name, a switch or a stepper. Not as usual: golden edge and value |
| Row of a person | One plate: face with flag, name, how he plays, disc. What can be pressed has a quiet arrow, bright under the mouse, the keys or the ring. The cross comes only then. What a row does not have keeps its room, so all discs stand below each other |
| Side | A small name above its rows, and a thin edge on each: green YOUR TEAM, red ENEMIES. Only enemy teams of several have a number: TEAM 2. No signs |
| Fact that can be copied | A flat field with a small sign at its end. It does not look like a key |
| Disc | Colour and start place in one, as on the map. A die: left to chance |
| Tile with a picture | The name lies on the picture. One size of letters for all of them |
| Panel | Plain steel without a pattern, also its corners: `Kit.Corner`, 5f7d8c. Its heading is white. Panels beside each other are equally high: with few rows the picture of the enemies fills the room, with many the rows do |
| Map | Fills its room. Where it has another shape it goes on beyond its edge, darker and out of focus |
| Kinds of match | One row with one size of letters. A language that has no room for it gets one field with a list |
| Window | Name, a line, the parts, the foot. What is behind it is almost dark |

## The climb

Measures and weights were written before anything was changed. Judges are fresh in every round, look at the same pages and know no earlier score.

| Measure | Weight | Start | Round 1 | Round 2 | Round 3 |
| --- | --- | --- | --- | --- | --- |
| Hierarchy | 16 | 72, 72 | 76, 74 | 79, 78 | 78, 80 |
| One look for one thing | 16 | 64, 66 | 72, 70 | 76, 76 | 76, 76 |
| Calm | 14 | 58, 58 | 68, 64 | 72, 68 | 70, 70 |
| Understood without help | 14 | 62, 64 | 70, 66 | 72, 74 | 72, 75 |
| Alignment and rhythm | 10 | 66, 68 | 74, 72 | 77, 76 | 78, 78 |
| Readable | 10 | 64, 66 | 72, 70 | 75, 74 | 74, 74 |
| Beauty and character | 10 | 76, 76 | 77, 78 | 81, 80 | 82, 82 |
| States | 4 | 70, 70 | 74, 72 | 79, 76 | 79, 76 |
| Right to left, largest letters | 6 | 74, 72 | 80, 80 | 83, 82 | 84, 84 |
| **Mean** | 100 | **66.4, 67.3** | **73.1, 70.9** | **76.4, 75.5** | **76.1, 76.7** |

**Round 1** changed: the steps and parts; the rules as ten rows with pictures; teams and level of seven computers as two fields; one size of names on tiles; gameplay in two columns without a picture; both portraits on the loading page; the end in one column; blue for everything that is chosen, also in the battle.

**Round 2** changed: one plate for each row, with its arrows only under the mouse; the player as the first row; shields and shapes for the teams and no numbers; ten flags with names; a locked START that says why; in the battle small signs for powers that wait, letters of the shortcuts only under the mouse, one fixed place for price, count and time, locked cards with their own name; one switch for all.

**Round 3** changed: rows below the names of the sides, no shields; panels beside each other equally high; own coast at the friends' table; the walking island in the same form; steel corners; no pattern on the panels of the battle; the powers behind one star; no strip for the queue; the bar at the foot of a card; words for wall, repair, sell and feedback; dim letters for the shortcuts, bright with Alt.

It brought half a point (75.9 to 76.4), so the climb ends here. The picture of the busy battle shows another moment than in round 2, a base below a giant instead of open grass, and is fuller for that reason too.

After the judges, and not judged: quiet arrows in a row show what can be pressed and fill the empty strip at its end; one bar of health for each type, its parts under the mouse; a green or red edge around the discs at the friends' table too.

**What is missing.** 88 was not reached, and 95 is further away. Named by both judges of round 3, the heaviest first:
- The busy battle: too many alarms at once. One red thing at a time, the clock of the enemy weapon inside the sea bar, the small pictures of powers behind the star, rings on the field only for whom the mouse points at.
- The letters of the shortcuts are too dim to read, and both would take them away at rest. They stay: they were wished for. A setting could decide it.
- The set-up has three full panels of one weight. Large only what is chosen, the flags and coasts behind a press. That is one press more, so it needs a decision.
- Small narrow letters on the build cards. Larger ones need a wider menu.
- Ready and chosen both sit on one tab, with a tick that means chosen elsewhere.
- The end of a match: medal, record and chart weigh the same.

## Texts that eleven languages still need

English and Arabic are complete. The part after # says what the word is about.

| Text | Arabic | Where |
| --- | --- | --- |
| BUILT | مبني | game/BuildMenu.cs:163 |
| Enough money in {0} | يكفي المال بعد {0} | game/BuildMenu.cs:325 |
| Your matches | مبارياتك | game/HomeScreen.cs:75 |
| {0} allies | {"zero": "بلا حلفاء", "one": "حليف واحد", "two": "حليفان", "few": "{0} حلفاء", "many": "{0} حليفًا", "other": "{0} حليف"} | game/KeptPages.cs:39 |
| {0} enemies | {"zero": "بلا أعداء", "one": "عدو واحد", "two": "عدوّان", "few": "{0} أعداء", "many": "{0} عدوًّا", "other": "{0} عدو"} | game/KeptPages.cs:39 |
| Coast | الساحل | game/KeptPages.cs:45 |
| Back to normal | إعادة إلى المعتاد | game/Menu.Parts.cs:105 |
| Wins in a row | انتصارات متتالية | game/RecordScreen.cs:232 |
| Fewer orders | أوامر أقل | game/SelectionPanel.cs:359 |
| All orders | كل الأوامر | game/SelectionPanel.cs:359 |
| With praise | مع التهنئة | game/Settings.cs:60 |
| No praise | بلا تهنئة | game/Settings.cs:60 |
| Rivals remember | الخصوم يتذكرون | game/SettingsScreen.cs:302 |
| Mixed#levels | متفاوت | game/SetupScreen.Players.cs:76 |
