# How the screens are judged

The menus and the battle screen get points from strict judges. This page says what they look at, how a round goes, and what came out.

## The judges

- Three for each area, new ones in every round. An area is the menus, or the battle screen.
- They are separate AI reviewers. Each one starts empty and gets one folder: numbered pictures, a list of what each shows, and the brief with the rules below.
- They do not know who made the game, that it was changed, what others said, or which score is hoped for.
- They compare with StarCraft II, Company of Heroes 3, Command & Conquer Remastered, Age of Empires IV and Anno 1800.

## The rules for the points

Each criterion gets 0 to 100. The score of a judge is the mean by weight, and the score of a round is the mean of its three judges.

| Points | What it means |
| --- | --- |
| 90 to 100 | As good as the best of those games. No real defect can be named |
| 80 to 89 | Would ship in a commercial strategy game. Only polish is missing |
| 70 to 79 | A good independent game. A careful player notices several defects |
| 55 to 69 | Works, but plainly unfinished or generic |
| 40 to 54 | A prototype |
| 0 to 39 | Broken, or defeats its purpose |

1. Everybody starts at 50. It goes up only for something that can be pointed at in a picture.
2. One open defect of high severity keeps a criterion at 65 or below, one of medium severity at 84 or below. High: a player is misled or blocked, or the game looks amateur. Medium: plainly noticed and annoying. Low: polish.
3. Every criterion below 90 needs findings, and they must explain the whole distance to 90.
4. The weakest screen counts.
5. Each finding names the picture, the place in it, the defect and a change that would remove it.

The rules stay the same in all rounds. Otherwise the numbers could not be compared.

### Menus

| Criterion | Weight | The question |
| --- | --- | --- |
| Identity | 20 | Do the screens say "a war for a shore that floods" at once? Is there art and a face of its own? |
| Hierarchy | 20 | Does the eye find the main action first? No dead areas, no crowding? |
| Navigation | 15 | Is it clear where one is, what is chosen, what can be clicked and how to get back? |
| Type | 15 | Does everything read easily? Nothing clipped, squeezed, or a wall of text? |
| Craft | 20 | Do all menus belong to one finished family? Nothing that looks like a default widget? |
| Content | 10 | Do the words help a new player to choose? Short, right, and without developer talk? |

### Battle screen

| Criterion | Weight | The question |
| --- | --- | --- |
| Field | 15 | How much of the battle stays visible? Do marks in the world help, or are they noise? |
| Glance | 20 | Can money, power, army, tide, health, threats and work be read in half a second? |
| Hierarchy | 15 | Is there a clear order, with even margins and nothing that collides? |
| Legibility | 15 | Do letters, icons and marks hold up over bright sand, dark sea and fire? |
| Commands | 15 | Is it clear what each button does, and what is ready, locked, too dear or in progress? |
| Craft | 20 | Is it one finished product with a character of its own, clouds included? |

## A round

1. Make the pictures: `tools/screens.sh FOLDER`. It always shows the same moments, so two versions can be compared. `PARTS="home,start army"` makes only some of them, and `tools/screens.sh FOLDER 1600x900 --mac` shows the names that the keys have on a Mac; the first word group and the second run side by side. It needs what `tools/look.sh` needs, and the battle parts take some minutes without a graphics card.
2. Give three new judges the pictures and the brief.
3. Check each finding against the pictures. What is not there is not worked on.
4. Change the game, and make the pictures again.
5. A round stays only when it is better and no criterion falls by more than the judges differ among each other. Otherwise the change is taken back.

Whoever changes the screens never gives the points.

## What came out

Menus. Each number is the mean of three judges.

| Round | Identity | Hierarchy | Navigation | Type | Craft | Content | Score |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Before | 33 | 41 | 56 | 45 | 38 | 40 | **41.5** |
| 1 | 81 | 76 | 80 | 80 | 79 | 73 | **78.5** |
| 2 | 81 | 77 | 82 | 82 | 79 | 78 | **80.1** |
| 3 | 81 | 80 | 83 | 83 | 79 | 77 | **80.5** |
| 4 | 81 | 79 | 83 | 82 | 79 | 79 | **80.5** |
| 5, with the new Gameplay page and rules | 81 | 78 | 82 | 83 | 80 | 78 | **80.6** |
<!-- MENUS: add later rounds here -->

Battle screen.

| Round | Field | Glance | Hierarchy | Legibility | Commands | Craft | Score |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Before | 63 | 72 | 72 | 67 | 70 | 73 | **69.6** |
| 1 | 76 | 77 | 79 | 76 | 76 | 76 | **76.7** |
| 2 | 76 | 78 | 78 | 76 | 80 | 76 | **77.4** |
| 3 | 78 | 78 | 79 | 77 | 82 | 76 | **78.2** |
| 4 | 76 | 78 | 79 | 76 | 80 | 75 | **77.3** |
| 5 | 78 | 78 | 80 | 77 | 80 | 76 | **78.1** |
| 6 | 78 | 79 | 79 | 77 | 82 | 76 | **78.4** |
| 7 | 77 | 79 | 78 | 77 | 82 | 77 | **78.2** |
| 8, after the merge with submarines, veterans and hackers | 76 | 79 | 77 | 76 | 80 | 76 | **77.4** |
<!-- BATTLE: add later rounds here -->

The goal was 95. It was not reached. The first round brought most of the gain, and from round 3 on the scores move by less than the judges differ among each other (up to 2 points). What still holds them down:

- **The models and their pictures.** Every judge compares them with games that had an art team. New panels do not change that.
- **Real flags** in an invented world. That is a choice of the game, not a fault of the screens.
- **Wishes that exclude each other.** One judge wants the unit card always equally wide, the next wants it to be only as wide as what it says. One wants less on the set-up screen, the next misses what was taken away.
- **The rules for the points.** One plainly noticed defect holds a criterion at 84, so 95 needs three judges who find none on any picture.

Rounds that brought nothing are in the table too. By the last rule above, round 7 should have been taken back: it scored no better than round 6. It stayed because it removes two plain mistakes, a hint that spoke against itself and a sign of danger over units that were safe.

The last round of each area judged the code after it was merged with eleven other changes, so its scenes are not quite those of the rounds before: the tide is longer, and the picture of the fleet comes from a match for the vents. After it a few things that the judges named were still put right: the dots around a fleet, the warning about shallow water, the tile of a building in work, the colour of a price, some labels. Nobody has scored those.

### December 2026: the screens as one piece

What was changed is in [interface.md](interface.md). Two rounds, with **one** new judge each instead of three, so a point more or less says nothing.

| Menus | Identity | Hierarchy | Navigation | Type | Craft | Content | Mean |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Judge 1 | 82 | 76 | 81 | 72 | 74 | 76 | **77.0** |
| Judge 2 | 82 | 77 | 80 | 76 | 75 | 81 | **78.3** |

| Battle | Field | Glance | Hierarchy | Legibility | Commands | Craft | Mean |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Judge 1 | 80 | 71 | 68 | 64 | 75 | 76 | **72.5** |
| Judge 2 | 80 | 74 | 73 | 68 | 75 | 77 | **74.6** |

The second judge still found things in the battle: names of orders that were too small, and red for ships that only wait. Both were put right afterwards, and nobody has scored that.

### December 2026: the battle screen in a late match

Seven rounds with three new judges each. The goal was 80, and it was not reached: rounds 6 and 7 brought nothing more. They saw six pictures of a real match after 15 minutes: 40 buildings, 60 units, a giant, powers and upgrades, by day at 1728x1117 and by night at 1600x900. Each number is the weighted mean of one judge.

| Round | Judges | Mean | What was changed after it |
| --- | --- | --- | --- |
| 1 | 71.2, 72.2, 72.1 | **71.8** | larger health bars, owned vents as small discs, one line at the mouse, one number for power, upgrades leave the menu when they are there |
| 2 | 72.4, 75.5, 73.9 | **73.9** | what is ready stands large and first, one thick bar for each kind, a giant keeps its bar in sight |
| 3 | 74.4, 75.6, 76.7 | **75.6** | fields are only an edge, work is a bar on its picture, times with signs at the mouse, a tick for what one has |
| 4 | 75.3, 73.9, 75.0 | **74.7** | one dark ground for every bar, no price on what one has |
| 5 | 76.0, 77.2, 76.0 | **76.4** | no bars on the body of a giant, no unit signs cut by a panel, what is too dear is clearly darker |
| 6 | 75.6, 75.8, 76.1 | **75.8** | seen: three wide columns with large names, the silo beside the clock, the own base as one ground on the small map. Changed after it: the picture of what is ready instead of a word, orange for who is hardly alive (nearly white was too calm), no lock beside the missing building, a sign with a number instead of a sentence in the clock |
| 7 | 75.9, 75.3, 75.7 | **75.6** | no words "No crossing" in the menu, a thin border for fields, a bar for each dear unit that is selected, wider small bars, a smaller picture of the missing building |

A round differs from the next by about as much as two judges of one round, so only the way from the first to the last says something. The changes after round 7 were not scored. New judges take the place of a repaired fault with a smaller one, and by the rules one fault of middle weight holds a whole criterion below 85, so the number stands still while the list gets milder.

What the last judges still name, and what was left:

- The small map is still full where the fight is, because units, the alarm and the view stand on a few points.
- The keys with Alt or Shift fill their buttons.
- The column of the powers takes room from the battle.
- The bar of a kind of units is one for all or one for each, as the room allows.
- The judges do not agree about the row of work: some want names there, some want only pictures.

The battle before and after: [interface-battle.jpg](../design/shots/interface-battle.jpg), left the old state and right the new one, after 15 minutes of the same start. The two matches went their own ways, because the game changed in between too.

### December 2026: missions and Conquest

One round with three new judges: 76.6, 76.6, 76.8, mean **76.7**. They saw the pages after the campaigns had gone into the head, each mission had become its picture, and Conquest had got the head and the edges of every other screen. All three named the same things, and these were put right afterwards. Nobody has scored that:

- The map of a mission had another size in each campaign. Now it fills one frame, and flags stand on it instead of dots.
- What can be attacked had only a thin ring. Now those signs are twice as large as the others.
- The help of both sides was a row of signs for each. Now it is a table.
- The panel of a new war lay on the coast. Now the whole coast stands beside it.

Before and after: [interface-missions.jpg](../design/shots/interface-missions.jpg), left the old state.

Pictures of the screens before and after are in [ui-review](ui-review).

## The models

In December 2026 three judges ranked all 64 units and buildings from four pictures of each, without knowing each other's opinion. They agreed on the weak ones: what had been put together from a few plain boxes. 31 were built again (`tools/shapes.py`, `tools/model_parts.py`, `tools/models`). Then two new judges saw each old and new version side by side, in mixed order and without being told which was which, and gave points by the scale above.

| | First judge | Second judge |
| --- | --- | --- |
| Old versions, mean of 31 | 56 | 55 |
| New versions, mean of 31 | 77 | 77 |
| New version better | 31 of 31 | 31 of 31 |

After that the propeller blades, the bow of the Sea Tigers and the glass were put right, which nobody has scored. What the judges still miss: more life in the white aircraft (Ghost, Nightjar, Shrike and Hush got 69 to 76), different poses within a squad, and a job that can be read from far away for the Hacker, the Codebreaker and the Crossing Rig. The other 33 models were not changed.

## What these numbers cannot say

- The judges are all of one kind. They may share a taste and a blind spot. People who play the game know better.
- They see still pictures. How a button feels, how something moves and how it sounds is not judged. The self-test checks that the buttons and keys work.
- The first set of pictures of the battle screen was unfair: the script ordered a building that Egypt does not have, and showed old messages. Its three scores (mean 69.9) do not count. The script was put right, the version before the changes was photographed again, and three new judges scored it. That is the row "Before".
- There is no picture of a defeat from before the changes. It uses the same screen as the victory.
