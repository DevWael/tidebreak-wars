# The first hour

What somebody meets who has never seen the game: the first screen, the first match, the first fight, the first tide, the end, and what then. Each part of the game was made by somebody who looked at that part. This page looks at all of it as one, with the eyes of a new player.

## The measure

Set before anything was changed, and before the first walk through the game. Ten points of 10 each. Full marks only when the sentence is true for every walk; half when it is true for most; none when it fails for most.

| | Point | 10 | 5 | 0 |
| --- | --- | --- | --- | --- |
| 1 | **One way in** | One thing on the first screen is clearly the first to press, and at most 5 others ask for a look | One leads, 10 others ask | One has to read to choose |
| 2 | **Quick to the first order** | 1 click and at most 15 s of own time until one can give an order | 3 clicks, 40 s | More |
| 3 | **One knows what to do** | At every step of the first ten minutes the next thing to do can be seen, and it works at the first try | It fails twice | One is lost for more than a minute |
| 4 | **The first shot** | An own unit fires within 90 s of the first order | 3 minutes | 6 minutes |
| 5 | **Something wonderful** | Within 2 minutes something happens that one tells a friend | 5 minutes | Not in the first ten |
| 6 | **Nobody waits** | Never more than 20 s in which nothing happens and nothing can be done, in the first ten minutes | 60 s | 2 minutes |
| 7 | **Few words** | At most 40 words on the screen at every step of the first ten minutes | 70 | 110 |
| 8 | **The sea is a pleasure** | The first tide surprises, one sees what it does, and nobody loses more than one unit to it without knowing why | Seen, not understood | It takes an army, or nobody notices it |
| 9 | **The end leads on** | The end shows exactly one good next thing, and it is a better match than the last | The right one is there among others | A list |
| 10 | **For everybody** | All of this holds in Arabic, with a controller, for a child of ten, and for somebody who comes from another strategy game and wants to play at once | Two of the four are worse off | Most are |

Seconds are those of the game. Loading depends on the computer and is told apart.

## How it was before

Six walks through the real program with an empty user folder, from outside, with mouse, keys and the made-up controller of Godot (`tools/visit.sh`, `game/Visitor.cs`). Two in English (one who follows the hints, one who does not), one in Arabic, one with a controller, one like somebody from Red Alert 3 who presses QUICK MATCH, one like a child who presses the picture of the castle.

| Measured | Value |
| --- | --- |
| Clicks from the program to the first order | 2 by PLAY, 1 by QUICK MATCH |
| Seconds until then, without loading | 22 by PLAY with 8 s for the set-up, 2 by QUICK MATCH when the way in is skipped, 17 when it is seen |
| **First own shot, who follows the hints** | **11:34 of the match, 716 s after the start of the program, 28 clicks** |
| First own shot, a good player (a computer on Hard in his place, 6 matches) | 1:29 to 4:31, and he wins after 8 to 17 minutes |
| First own shot, who ignores the hints and sends his three vehicles away at once | 1:24. They are lost to the last by 5:00, and then nothing happens |
| First own shot, mission The Mount | About 25 s after the army is sent to the castle |
| Longest time in which nothing happens | 1:37 to 11:15: buildings and tanks come, but no enemy, no shot, no sea on the screen |
| Words: first screen, set-up, loading | 43, 78, 85 |
| Words in the match, first 4 minutes | 64 to 114 |
| Words in the mission, first 3 minutes | 27 to 35 |
| Buttons: first screen, set-up | 14, 55 |
| Times one does not know what to do next | After the first tank (3:44), for as long as it takes to find the enemy |
| End of the walk that follows the hints | The main building fell before 18:21, with 12,079 money not spent. Lost at 19:34; the last minute was played by a computer that did not build |

## The ten worst points

In order of weight. The seconds are those of the match, where nothing else is said.

1. **Nothing happens for eleven minutes (1:37 to 11:15).** No shot, no enemy, no surprise. A good player fires after two to four minutes. Only who does what the hints say waits, and who sends the first three vehicles into the dark at once loses them (1:24). ![](../design/shots/first-hour-was-1.jpg)
2. **"Now find the enemy base and destroy it", and the map is black (3:44).** The hints end at the moment in which one needs one. No direction, no mark. The army drives into grey clouds. ![](../design/shots/first-hour-was-2.jpg)
3. **The sea comes and one does not see it (5:00 to 8:00).** The idea of the whole game is a word and a line in the clock. The base stands on high grass, and the water stays out of the picture. ![](../design/shots/first-hour-was-3.jpg)
4. **PLAY opens a page with 55 buttons (2 s).** Ten countries, eight maps, eight colours, eight start places, four levels, seven kinds of teams, four kinds of match, before one has seen one tank. ![](../design/shots/first-hour-was-4.jpg)
5. **The first thing over the match is a card about a Casting Pit (0:02).** The mouse is still where START was, and there the build menu opens its card. With a controller it stays for good, because the pointer stays there. ![](../design/shots/first-hour-was-5.jpg)
6. **The best first match is a small line on the third row (0 s).** The Mount has a castle, an army at once, 27 words, a fight in a minute and a sea that closes around it. A new player gets there only by chance. The first screen has six more ways into a match, and three keys for saves, replays and a record that are all empty. ![](../design/shots/first-hour-was-6.jpg) ![](../design/shots/first-hour-was-mission.jpg)
7. **Easy is not easy (11:15 to 19:34).** The first attack goes on until the base is gone, and Easy even has a nuclear missile on its way at 18:21. ![](../design/shots/first-hour-was-7.jpg)
8. **The end offers five keys of the same kind, and the gold one is the same eleven empty minutes again.** After a loss nothing easier or shorter is offered. ![](../design/shots/first-hour-was-8.jpg)
9. **Everything at once in the build menu (2:34).** Fifteen vehicles with names like Static, Domna and Thunderhead, most of them grey. The tank that one wants needs a third building, and the hint for it comes only then. ![](../design/shots/first-hour-was-9.jpg)
10. **85 words while it loads, for three seconds.** Nobody can read them, and "Hold V to see what floods next" speaks of a thing that one has not met. ![](../design/shots/first-hour-was-10.jpg)

**What is good and has to stay:** the way in over the coast, the hints from the first power plant to the first tank (every one worked at the first try), the green frame of what is ready, the end over the real field, the Arabic side, which has the same order and no broken line.

## What was changed

Everything here is for somebody who has never played (`game/Newcomer.cs`). Whoever has played before sees the same screens and the same matches as always, except for the two points at the end. No text explains anything, nothing is locked, no window opens, and no key has changed.

| | For a new player | Why |
| --- | --- | --- |
| **First screen** | PLAY, QUICK MATCH, and MORE for all the rest. After the first match it is the usual one | There were 14 keys to read |
| **PLAY** | The Mount on Easy, at once, with no page before it | An army, a castle and the sea, and the first shot after 25 s |
| **QUICK MATCH** | An easier match with a base, until one is won: two tanks more at the start, the ground is known, no big weapons, giants or powers. The enemy earns half, builds at 60% and shoots at 80% | With the usual Easy an Easy computer that wakes up after five minutes in the place of the player lost 3 of 3. Now it wins 12 of 12, after 11 to 24 minutes |
| **A visitor** | A light vehicle of the enemy comes over the water to the tanks and is there within a minute | Nothing happened for eleven minutes. It was a tank first, and it took the smelter of whoever had his tanks elsewhere |
| **The sea** | The match begins as the sea leaves. The sea bed comes up while one builds, and the way to the enemy is dry as the first tank is ready | The first water came while the first army was on its way |
| **After the first tank** | A sign at the edge of the screen: "Destroy the enemy base". A right-click on it sends the army there | The hints ended just there |
| **The build menu** | Only what can be built, until the first tank. Units show their picture and their price, the name is on its card. The card goes when its picture is clicked | 125 words at the most |
| **The set-up** | Country, coast, level, teams and START. MORE opens the whole page and it stays open | 56 keys. A fresh judge gave it 52 of 100 for somebody who sees it the first time, and the short one 80 |
| **Loading** | A picture, who plays, and the bar | Nobody could read 85 words in three seconds |
| **The end** | After a win: main menu, play again, and in gold a new coast | The golden key led to Medium, straight from the easiest match |

Two things are for everybody. **No card stands over the match before the mouse is moved,** because it still lies where START was. **The Mount is shorter:** the sea comes after 2:20 instead of 5:00, on Easy the attacks on the castle come closer together, and the view begins with the army and the castle in one picture.

### Decisions

- The help is in the match itself (`MatchSetup.SeaFrom`, `Aids`, `Bonus`), so a save and a replay have it too. The visit is an order in the log like every other one.
- A win in the easier match counts in the record. It is a match on Easy, and to say anything else would be one more text.
- A table of PLAY TOGETHER never gets any of this. (The start of the sea travels to other computers since [middle-game.md](middle-game.md), but the help does not.)
- "Never played" means: no match that is over, saved or to be seen again, no mission, no war, and no choice in the set-up. The easier match goes on after a loss, and ends with a win or with the first change in the set-up.
- Tried and taken out: to send the first army to the enemy base by a hint (the match was over after three minutes), or to a vent in the middle (a fight in 4 of 6). A match that begins at low water: the first army met the rising sea on its way.

## How it is now

| Measured | Before | PLAY | QUICK MATCH |
| --- | --- | --- | --- |
| Clicks to the first order | 2 | 1 | 1 |
| Seconds to it, without loading | 22 | 7 | 12, or 2 when the way in is skipped |
| First own shot, who follows the screen | 11:34 | 0:25 | 0:47 |
| First own shot, 12 matches with other luck, one plays who does nothing | | | 0:46 to 1:02, in all 12 |
| Words: first screen, loading | 43, 85 | 14, 4 | 14, 20 |
| Words in the first ten minutes | 64 to 125 | 39 to 52 | 51 to 66 |
| The sea changes the ground on the screen | not seen | from 2:20 | from the first second |
| Who follows the screen and then attacks | lost at 19:34 | | won at 6:39 and 6:54 |
| Who gives one order and nothing more | | holds the castle at 6:30 | |

## Easy for a beginner

A helper who knew nothing sent 83 units at the usual Easy and lost nearly all of them ([player.md](player.md)). So the match tool has a beginner of its own: `beginner` in the speed test. He gives one order every three to six seconds, builds what the menu offers, a few of each card, sends everybody to the enemy start with one order when 15 are there, and later ones after them in fives. He repairs nothing, knows no counters and uses no power. A second one waits for 40.

**What it was, 256 matches on the four maps with two start places:** he won 20. In only 81 of them did he ever have 15 units together. Easy was plainly larger: three extractors to his 1.6 at minute 10, and an army of 9,200 to 5,900 at minute 15. The reason for that was small: Easy's two hovercraft explore, shoot at what they meet, and took an extractor of his in the first five minutes in 113 of the matches. 61% of his units fell at home. By killer: vehicles 43%, aircraft 32%, soldiers 14%, turrets 9%. No single weapon, and not the walls.

| 30 minutes at most, with other matches than those that the numbers were chosen by | Before | Now |
| --- | --- | --- |
| He sends 15 at once, 256 matches | 20 won, 217 lost, 19 open | 174 won, 9 lost, 73 open |
| A win takes, on average | 21 min | 18 min |
| Units sent, lost | 8, 7 | 28, 19 |
| Buildings of the enemy destroyed | 1.7 | 10.8 |
| He waits for 40, 32 matches | 0 won, 28 lost | 8 won, 24 open |
| Unlimited money, both kinds, 64 matches | 11 won, 52 lost | 45 won, 15 lost |
| Large maps, 45 minutes at most, 32 matches | 0 won, 32 lost | 8 won, 10 lost, 14 open |
| Somebody who does nothing loses, 24 matches | 24, after 13 min | 24, after 24 min |

**What Easy does otherwise** (`Builder.Gentle.cs`), only against a person, and not in missions, survival or on the walking island: its hovercraft explore only their own half. Its army stays at strength 5 until minute 12 and grows by one every two minutes, and nothing is dearer than what is left of that: a single Colossus was twice such an army. It sends parties of 3, builds one factory, and lets it rest for 30 s after each unit. Aircraft come from minute 18, a giant or a big weapon from minute 30. With unlimited money it takes 360 s for each step to being rich and expects less of what it does not see. Its units hit and hold as they always did, and everything costs it the same.

**What did little:** fewer extractors, one turret instead of three, attacks that turn round after 40 s, choosing units by chance, calling only two units to defend. **The hovercraft alone** brought him from 6% to 27%, the small army without them to about 55%.

**The large maps were not reached at first,** Storm Coast among them. He has four times the army of Easy at minute 20 (15,500 to 4,600) and still does not win: the way is long, his units arrive over almost four minutes, in fives, and those that he loses he loses late, when Easy has aircraft, and from minute 30 giants and big weapons.

So where the bases are more than 500 m apart (the two next to each other on the small coasts are 440 m apart at most, on Storm Coast 530 m), Easy gets its airfield from minute 30 and not from minute 18: aircraft caught his army on the long way and did 32 % of the harm. 48 new matches of 45 minutes on Storm Coast, Salt Coast and Great Delta: 24 won and 2 lost, before it 14 won and 5 lost. On Great Delta it is still only 2 of 16. Whoever does nothing on Storm Coast still loses 8 of 8, after 36 minutes and not 28.

**Not proven:** no person has played against it. On the small maps the open matches are those in which his first attack fails and he goes on in fives: in 33 of 37 he had attacked before minute 20.

## Scores

| Point | Before, own | Before, fresh eyes | After the first repairs, fresh eyes | After the second, fresh eyes | At the end, own |
| --- | --- | --- | --- | --- | --- |
| 1 One way in | 4 | 5 | 7 | 10 | 10 |
| 2 Quick to the first order | 7 | 7 | 10 | 10 | 10 |
| 3 One knows what to do | 3 | 3 | 7 | 7 | 9 |
| 4 The first shot | 0 | 3 | 10 | 9 | 10 |
| 5 Something wonderful | 0 | 2 | 5 | 6 | 8 |
| 6 Nobody waits | 0 | 3 | 6 | 5 | 7 |
| 7 Few words | 2 | 4 | 7 | 6 | 7 |
| 8 The sea is a pleasure | 1 | 4 | 6 | 7 | 8 |
| 9 The end leads on | 3 | 4 | 5 | 6 | 8 |
| 10 For everybody | 5 | 4 | 7 | 7 | 8 |
| **Together** | **25** | **39** | **70** | **73** | **85** |

Each fresh judge was another one, saw only pictures and the measure, and was told no earlier score. The first saw 23 pictures, the second 31, the third 35.

**The aim of 90 is not reached.** The third judge gave 73. After that the unit names, the powers, two of the five keys at the end and the longest quiet minutes in The Mount were taken away, and only the own score was taken again: nobody else has looked at the last state. What stands in the way of more:

- **40 words at every step** cannot be had in a match with a base. The clock, the money, seven buildings with their names and the bar of the army are about 50. Less would hide what one needs.
- **20 seconds without anything** neither. The army drives for 70 s to the enemy base, on the smallest of the large maps. One can build meanwhile, but the screen shows the own base.
- **The sea returns after 7:56 in the quick match,** and who attacks well has won by then. Earlier it would meet the first army on its way.
- **The end of The Mount** still has five keys, because it is the same one for old players.

![](../design/shots/first-hour-now-1.jpg) ![](../design/shots/first-hour-now-2.jpg) ![](../design/shots/first-hour-now-3.jpg) ![](../design/shots/first-hour-now-4.jpg)

**Not proven:** no person has played it. All walks were made by a program that is led from outside, so nobody has laughed or sighed. With a controller only the way into The Mount and to the castle was played, and the quick match only as far as the first selection.

`PARTS=firsthour tools/selftest.sh` plays the first screen, both ways in and what must not change for old players.

## PLAY says what comes

Two strangers with nothing but the window (`tools/hand.py`) pressed PLAY first, did not expect a mission of fifteen minutes, and left it. One of them then kept away from PLAY for 13 presses, because nothing said that it does something else later. So the golden key has a small second line, as CONTINUE has: "Mission, The Mount, ≈ 15:00" on the first start, and "Kinds of match" as soon as it opens the set-up, until the player has opened the whole page there. No new words. A third stranger expected the mission before the press, left it, and was at the set-up again with one press: the line at the mouse decided it. The same word for two things still made them doubt first.
