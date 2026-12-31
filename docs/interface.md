# The screens as one piece

How the menus and the battle screen hang together, what was decided for it, and how to keep it so. How they are judged: [ui-review.md](ui-review.md). Words: [wording.md](wording.md).

## The ways

| From the start of the program to | Clicks |
| --- | --- |
| The match that was left | 1: CONTINUE |
| The same choice as last time | 1: QUICK MATCH |
| A match of one's own | 2: PLAY, START. Each change in the set-up is one more |
| A mission | 2: its word, START |
| The war for the coast | 1 to the map |
| The challenge of the day | 2: its word, START |

## The first screen

`game/HomeScreen.cs`, the foot in `game/Slab.cs`.

- **At the left the ways into a match,** as words: missions, conquest, rivals, the challenge of the day, play together. The one that is pointed at has the blue bar and only then its second line: the next mission, how far the war is, today's map. At rest a word has a sign only when something happened: the face of who wants a revenge, a tick and the time of today's challenge.
- **The golden key** at the lower right is PLAY. When a match waits it is CONTINUE, with the country, the map and the time, and PLAY is the first word at the left.
- **At the foot** settings, the armoury and YOUR MATCHES: saved matches, replays, record and medals are four pages of one screen. QUICK MATCH begins at once: it has the sign of play, and below its name the country, the map and the level of last time.
- **Above at the right what is not play:** in one line and one form of letters: small and quiet the version and the credits, then how to play, the globe of the languages, quit. With long words the quiet ones stand below.
- **One left edge** for the sign, the words and the foot (`HomeWay.Edge`).
- **The picture stays bright.** One long fade gets lighter from the edge with the words to the middle, and a light one lies along the top (`HomeShade`). Neither has an edge that can be seen. The letters of the sky have a thin dark ring (`HomeGlow`). Part kit of the self-test puts the lightest that each place of the film ever is, over all its pictures (`tools/film_light.png`, made by `tools/film_light.py` after each new film), behind the whole page, in English, Arabic and German, and measures how far each word stands out from what is around its letters: 4.5 for small ones, 3 for large ones.
- **Who has never played** has only PLAY, QUICK MATCH, MORE, settings, language and quit. PLAY begins The Mount at once, MORE brings all of this page. After the first match it is as above: [first-hour.md](first-hour.md).
- Gone: the four doors with pictures.
- `assets/menu/coast.webp` is a picture of the real map: `--coast=FOLDER --coast-at=day,0`, cut to 1360 x 660 from (330, 125). Make it again when the coast changes.

## Your matches

`game/KeptPages.cs`. Saved matches, replays, the record and the medals are four pages of one screen: `SavesScreen`, `ReplaysScreen` and `RecordScreen` share the row of keys in the head, and `Main.ShowKept` shows the other one. The key on the first screen opens the page that was open last. From the pause of a match the row is not there.

- The panel beside a list says only what the lit row does not: the picture, the kind of match, the enemy. Why a file cannot be opened stands in its row, and only there.
- The record keeps four large facts. All else is in the table.
- A medal is its picture and its name. What it is for stands below, for the one under the mouse or the one that is chosen.

## The set-up

One page with two entrances. `game/SidesScreen.cs` is the page: `.Bands.cs` (the two sides), `.Panel.cs` (all about one player), `.Stage.cs` and `.Marks.cs` (the coast between them), `.Coasts.cs` (its window). `game/SetupScreen*.cs` and `game/TogetherScreen*.cs` only say who plays and what a press does. Everything in one view: **your team** at the left edge, **the enemies** at the right edge, **the coast** large between two slanted edges, green and red. From right to left all of it is mirrored, but not the map.

- **Who is new has a short page:** the own country, the name of the coast, the level, the usual teams, START. MORE turns it into the page described here, for good, and keeps what was chosen. Who began before there was a short page never sees it. It is kept in `setup.cfg`, not beside the choice of match, because a saved choice ends the easier first match.
- **The foot** (`SlabFoot`): BACK, RULES and START. They are signs with a word, without a frame.
- **A band for everybody who plays:** face, flag and name, below the flag the disc and below the name the level. The enemies are the exact mirror. Nothing on it is a key of its own. Only where a press opens something a small arrow stands behind the name, the same as behind the name of the coast; a guest sees none at the others. The own face is the only bright one.
- **A press on a band** opens one panel beside it, over the coast: ten flags, level, colour, start place, side, and SEND AWAY. For the own band the panel is wide and begins with the army of the country: see [ten-countries.md](ten-countries.md). The flag of a person cannot be chosen for a computer. Every choice is one press, and the panel stays open until somebody presses elsewhere, or Esc and B. A press on another band goes over to that one. Above the flags, the colours and the places stands the name of the one under the mouse, and who has it.
- ONE MORE COMPUTER stands at the foot of the side of the enemies.
- **Their size:** one enemy is a whole portrait, more are bands that get lower. The own portrait gives up height for friends. All words of a side stand in the width that it has at its foot, and flags and discs are one straight column, names and levels the next: the same two columns with one enemy and with seven (`Form`). A face shows its whole head (`FaceArt.Near`, `FaceArt.Over`).
- **The coast** is seen as a whole in a frame that is the same for every coast (`Fit`): between the two edges, below the fields and above the name. Where it has another shape the picture goes on, dark and out of focus. The map of a mission or a sharp battle fills the same frame. A click on a number takes that place, a second click gives it back to chance. Places that somebody has are large, free ones small. Who leaves his place to chance has a question mark in a ring, on the band and in the panel. With a friend beside you a plan can be drawn on the coast: there the pointer is a piece of chalk, and no other sign says it. In a match without start places the disc is only the colour. The names, the vents and the lines between near places come when the mouse is on the map; an enemy at the door is always marked, and a plate at the line says who it is.
- **Above the coast** fields of one size on every page: who plays, and the level of all. With a single enemy his level stands only in his band. The last line of the first list is survival, and there the same field leads out of it again; the list of its levels says when the first wave comes, and the ally is a field on your own side, below you. Survival also has a word on the first screen. Without it somebody who had never seen the game pressed every other word there first, and saw it only at the twentieth press. SHARP BATTLES has none: it is the first page of MISSIONS, with a star, and its name and stars stand in the line that MISSIONS shows under the mouse. Another stranger needed three presses from the list of the first screen: MISSIONS, Sharp battles, START. The first screen before and now, survival, the sharp battles: design/shots/ways-to-play-0.24.jpg.
- **The name of the coast** opens the window of all coasts: the chosen one large, a tile for each, New coast ([new-coast.md](new-coast.md)) with its number and the key for another one, and Own coast ([own-coast.md](own-coast.md)) with COASTS and DRAW. While a coast is drawn a line goes over an empty chart, and everything else can be chosen meanwhile.
- **Rules:** the kind of match is their first row, and the others follow it. It is a list and no switch, because there are five kinds, and eight with friends. Below the word RULES stands which one is on, and behind a small dot what is not as usual. What has no room there is counted: "With bases • Night, Unlimited money +2". START never moves.
- **One press is enough:** a press beside an open list or panel closes it and counts for the key that it meets, so START begins at once.
- Who is left to chance is a dark outline with a question mark (`game/Unknown.cs`), each another one and none of a real commander. When all computers are left to chance the word "Surprise" stands once, beside the name of the enemies. There are no dice.
- A computer is called by its country everywhere on this screen. One left to chance is "Computer 3" on the map and in every note, and two of the same country have their number too. A single one left to chance is "Surprise".
- While the settings give every side a fixed colour, the own colour cannot be pressed.

![](../design/shots/set-up-short-en.jpg)

- Gone: the window "Who plays, and where?", the window for the ally in survival, the line with seven rules, "8 teams" on every map, the sentence about the map, the legend.

## The table of a match together

The page of the set-up. What only friends have stands in the same places:

- **A band** has the name of the person, and below it READY in green, "Not ready" or "Host", and the cups of tonight. Before these words stands the sign of a person; computers have none. A free chair says WAITING. The host opens every band; for a person he can choose the side or send him away. A guest opens only his own, and all that the host decides stands there without a plate and cannot be pressed.
- **The foot:** BACK, RULES (its first row has mission, tournament and sharp battle too, as far as the people at the table can play them) and the address, which a press copies. A guest cannot open the rules, but reads below the word what is played. A locked START stays START, dim, and says why in a small line below. A guest has READY there, and when he is ready the same line.
- **Above the coast** who plays with whom and the level, after a match also CHANGE SIDES. LAST MATCHES stands beside the name of the own side.
- **A mission and a sharp battle:** its map stands where the coast stands, its name opens the others, and in place of enemies there is its picture with what is said or asked for. **A tournament** has its plan there.
- **The page before it** (`TogetherScreen.Door.cs`) has the own face at the side with a field for the name beside the flag, and next to it a band for each match in the house: who opened it, its coast, the players, and what a press does. While none is found the sea is there, and says that the game looks. Below the matches the picture begins above the masts, so no ship is cut. Two hosts of the same name have a number. The address stands in the foot.

## One hand

- **Back** is always at the lower left, 170 x 56, and Esc does the same. The war for the coast has it there too now. The main key is golden and always at the lower right of what it belongs to.
- **The pages of a screen** stand in the head at the right: `Menu.Head(body)`. 
- **Large pictures** have a thin steel edge and steel corners; under the mouse the picture gets lighter, its edge stays.
- A new page takes `Menu.Screen`, `Menu.Head`, `Menu.Panel` and `Menu.Key`, and needs no sizes of its own.

## The battle screen

Looked at in a late match: a base of 40 buildings, 60 units, powers, upgrades and a giant, by day and at night (`PARTS="late-base,late-army,late-giant" tools/screens.sh FOLDER 1728x1117`, and the same names with `-night`). Fewer and larger things:

### One alarm at a time

All that calls has a rank in one place, `game/Alarms.cs`. **Only the first has colour and moves.** The others stand still and grey: they can be read and pressed, voices and sounds are as they were, and the next one takes the colour when the first is over. A new part that wants to warn asks `Hud.Alarms.Lights(kind)` and has no red of its own.

| Rank | What | Where | Why there |
| --- | --- | --- | --- |
| 1 | A big weapon is on its way | the strip below the clock | It can end the match in seconds |
| 2 | An enemy weapon is ready | red in the clock, with sign, name and time | It can end the match at any moment |
| 3 | An enemy has nearly held the harbour long enough | the strip of the harbour | It ends the match |
| 4 | The own base is attacked, taken or hacked | picture and words of what is hit, below the clock (`Alerts.BaseHit`), a red disc on the small map, tabs of the groups | Without a base the match is lost |
| 5 | An enemy weapon is ready in less than a minute | as 2 | There is still time to act |
| 6 | The sea takes vehicles or leaves ships dry | the clock, with sign, number and words | Units are lost for certain |
| 7 | Rockfall, volcano and so on begin soon | the sign beside the clock | One can still leave |
| 8 | Units, trucks, vents or places are attacked | as 4 | Units may be lost |
| 9 | The sea turns in half a minute | the time in the clock | Nobody is in danger yet |
| 10 | Too little power | the number; the upright bar is red and beats slowly as long as it lasts | It slows down, and it can last long |
| 11 | No money, work stands still | the number and the words | as 10 |
| 12 | Bad weather in ten seconds | the sign beside the clock | It costs nothing |

- **An attack is news for 7 seconds.** When it goes on, its ring stays on the small map, grey, and the next alarm has its turn. Else a long fight would hide the sea. Two things stay an alarm for as long as they last: somebody shoots at the main building, and one building falls after the other.
- **At most three things call:** the clock with its alarm, what is chosen, and what is ready. The self-test holds the match and looks which panels still move: only the clock may.
- **A state is no alarm.** Too little power is a red number that stands still while something graver has the colour.
- What is no alarm does not move either: a building that is ready, a choice of powers, a vent that is fought for.
- `--only=alarms` makes four of them at once and ends them one by one.

### What stands where

- **At the right one piece of steel** (`SteelConsole`): time and speed, the small map, money, power and army, the pages, the tools, the cards. It ends below the last card. The star of the powers is no page: it stands at the end of the line with the name of the page, at the same place from the first second.
- **Cards:** one grid of three columns and one size on every page, up to twelve at once with their whole names. Only a page with more than twelve has leaves: a key "1/2" beside its name, or the wheel over the menu.
- **At the top the clock:** the phase, what comes next and when, and the height of the water with a disc on it. While somebody holds the sea an hourglass stands in the disc, and the ring around it runs out. A press on the warning shows the first of those in danger. At its end a small grey sign with its time for each big weapon, whose it is stands in the card under the mouse. In its last minute that of an enemy takes the place of the alarm in the clock.
- **At the lower left the units**, only as wide as what they have to say.
- **Circles on the ground** are only there for what is chosen or under the mouse: ranges, shields, heaps of wrecks, the borders of vents and places, the badges of the own soldiers. A shield also shows itself when it is hit, and a border while somebody takes the vent. The rings of enemy traps, cold and mines stay: they warn of a loss.
- **Names of vents and places** come under the mouse and with Alt, and only then. While somebody takes one, and for five seconds when the owner changes, there is a small plate with the sign and the bar.
- **A field at rest has no words.** Names, times of arrival and "stays with ..." are there only at the mouse, and go when it has lain still for four seconds. A loss to come stays. At a sign of an order its words come when the mouse is on it, or all with the key for plans. Found, aground and drowning are signs, with their word under the mouse. What an enemy does to a unit just now (hacks it, takes it over, lifts it, a mine, ice that melts) is still said in words where it happens.
- **Three quarters of the screen are open ground** at 1600 x 900 in the busiest moment: `Hud.Covered`, checked by `--only=alarms`. `PARTS=late-army tools/screens.sh` prints it.

### The parts

- **Red is for the enemy, for what is lost, and for a price that is too high.** What only waits is amber.
- **Over the units** one thin bar, for friend and enemy, and only for who is chosen, under the mouse, or was hit in the last four seconds; then it fades. In a chosen army of more than eight only the hurt ones have one. The setting "Health bars on all units" and its key show all. No group number, and the rank only when up to eight units are selected or at the mouse. Who stands under or behind a giant has no bar over its body, and the bar of a giant never goes behind the panels at the top.
- **At the mouse** losses each have their line. Of all others there is one for vehicles and one for ships: when the last is there, and beside a wave how long it stands before the sea. A short wait, and a place that floods much later, are only told with Shift.
- **The small map** has a small disc for each vent that somebody holds. Only a free one is large. Each base is one quiet ground. Units of one side that stand near each other are one mark, larger for more of them: round for your side, a diamond or the sign of the team for an enemy, and the enemies lie on top. The chosen army is white with a blue edge. What a unit or a building is one sees in the field, not here. A start place that was not seen yet is a "?" (`Minimap.Starts.cs`): whoever has an army knows where to look. Only an alarm is a red ring or blinks, and the hit base is the strongest of all marks: a red disc that beats.
- **Money, power, army:** one number for the power, what is left or what is missing; then the whole field is red. The upright bar at the side of the small map says how much is made and used, and what a building would change: [power-bar.md](power-bar.md). Who holds the vents stands in the card at the mouse, in numbers: a thin bar for it below the income was a riddle.
- **Chosen is blue** everywhere: the page, the tool, the stance, the group, the leading unit. Ready is the green word with a green edge. A tick is only in switches. Gold is for the one main thing or a warning.
- **Something is ready:** one small green dot, on the tab, on the key of the other leaf, or at the star, and nothing else. One press on a tab with a dot opens the page and takes the building up. Exactly one tab is blue, the open one. What is made, how many and how far, stands on the cards. A right-click on a picture cancels.
- **A picture in the build menu** takes its whole card; the last line of the name has a strip below it, a first one lies on the foot of the picture. All names of a page have one size: the largest with which each has room in one line or two, at most 22, never below 18 in English. The price, or the time while it is made, is a dark tag at the upper right, how many one at the upper left. The progress is a thin bar at the very edge below. Locked: a dim picture, a bright name and a lock; the card under the mouse shows the building that opens it large, with its name. A full queue is no lock: the price is grey until there is room again. A giant that stands says BUILT, an upgrade DONE.
- **The upgrades of a page** leave it together, with the last one. Until then each keeps its place and says DONE, and no other picture ever moves for it.
- **Orders:** attack-move, stop, retreat, the stance and the ability, each with its name. While the ability rests its time stands in its key, and a right-click on it switches "Automatic", which also stands behind "+". The key "+" opens all others right above it, beside the mouse, and that is remembered. The keyboard has every order all the time.
- **The letters of the shortcuts** are away at rest. All of a panel are there while the mouse is on it, the one under the mouse brightest, and all on the screen while Alt is held. With a controller in the hand there are none.
- **Pages** have a sign, and the name of the open one stands above its pictures. **Wall, repair and sell** are keys with a sign and a word below that name, on the pages base and defences. Their shortcuts work on all.
- **Powers:** at rest a star and the points, quiet and without a frame, with a green dot when a power can be used or taken now. A press, or Alt + O, opens the column with all of them, and it stays as it was left. While Alt + O is held, the numbers choose.
- **The way back to the chosen army:** a press on its large picture, or its group number twice. No arrow stands at the edge of the screen. Chosen units behind the panel at the right have a small sign at its edge: up to eight one for each kind, an army one for all. A right-click on the picture lets the next type lead. The rings in the field are as clear from far away as from near.
- **The unit card** has up to nine kinds of units, and a key for the next ones. Once somebody is hurt there is one bar for all of its kind; under the mouse a part for each. What they have been given stands in the card under the mouse, and so do the facts of a single unit that have no room in letters of 18.
- **How many** is always "×4", on cards, on tiles, on groups and over squads; the speed is "×2".
- **Health** is green, yellow, and deep orange for who is hardly alive. Red bars are the enemy.
- **Fields on the ground** are only a thin edge, and not green: green is for what is selected.
- The tide clock says the phase once.
- The strip "Left-click: build here" goes with the hints of the first match, when somebody switches them off. What a strike would hit, and sea legs, stay.
