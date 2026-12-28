# The story of a match

Who has lost wants to know where. Who has won wants to see it again. So the whole match runs by on its coast in twenty seconds, seen from above: the sea rises and falls, bases grow, armies are bodies that flow together, attacks are arrows, and what fell stays as a shadow.

It only reads the tape of the match. Rules, fingerprints, records, saves and replays are the same with and without it.

## Where it lives

The table at the end had a line with up to six signs that all looked alike, a large picture of one unit, and up to six keys. None of it said where the match was lost.

- **On the table the small map takes the place of the unit's picture.** It runs by once, by itself. A press opens the page.
- **The line on the table keeps at most four signs.** The one where the match turned is golden and larger.
- **The unit of the match and the key Film moved to the page.** So the table has one key less, and no name and number beside the map.
- **On the page of replays** a press on the picture of the map opens the same page for that match.

## The page

| Part | What it shows |
| --- | --- |
| The map | The match at one moment. A golden ring closes on the place where it turned |
| The line below it | How strong each side was. Between the own line and that of the strongest enemy lies the colour of who had more. Gold on its ground: money that lay unused |
| Beside it | Up to three things that were different in this match |
| Watch | This moment as a replay. From there Esc leads back to the same moment |

Any moment can be held: press or pull the line, the arrow keys, or the cross of a controller. Space or a press on the map lets it run on.

## What it finds

- **The turning point** (`src/Film/Tipping.cs`). For each minute: how much further ahead the winner was after it and stayed for good, how much of the enemy's strength was gone, and how open the match still was before. The product decides, and somebody must have fought in that minute. A base that burns when all is over turns nothing. Money counts as strength, or whoever builds first looks stronger.
- **The unit that did the most:** by the worth of what it destroyed.
- **The kind that died for nothing:** at least four fell, they were an eighth of all that was lost, and they destroyed less than a quarter of their own worth.
- **Unused money:** at least 4,000 for a minute or longer, a sixth of what stands in the field, and clearly more than the enemy left lying.
- What did not differ is not shown. There is no advice.

**A match that can still be continued** shows only what the own side saw, and no turning point: the line has the enemies as far as they were known.

## How it works

The second match that plays the tape for the film (`FilmWork`) is also watched by `Chart`, which notes once a second where everybody is. It begins when the match is over, on a thread of its own, so the running match pays nothing and the result never waits: the map comes when it is ready.

| File | What it does |
| --- | --- |
| `src/Film/Chart.cs` | Where everybody was, buildings, losses, fights, attacks |
| `src/Film/Tipping.cs`, `Lesson.cs` | The turning point, and what was different |
| `src/Film/StoryClock.cs` | Which moment is seen when: slower where much was lost and where it turned |
| `src/Film/Saga.cs` | All of it together, finished |
| `game/StoryMap.cs`, `story_map.gdshader` | The map |
| `game/StoryStrip.cs`, `StoryPage.cs`, `Main.Story.cs` | The line, the page, the ways there and back |
| `tools/story.sh`, `tools/story_sheet.py` | Pictures of it, and one sheet with the course of many matches |

## Open

- **The turning point is not proven yet.** On the 27 matches with which the rule was made, it agreed with a reading of the curves in 22, to about 40 seconds. That says little: the proof needs other matches and a judge who does not know its answer.
- **A match about vents only** is decided by points, and the turning point still looks at strength.
- **Playing on from a moment does not exist in the game.** A replay has no computers that think, so nobody could play on against them. It has to be built.
- Missions have a result of their own and no story yet.
- Not looked at yet: more than two sides, Arabic, large text, a controller. Not measured yet: the time that it takes.

![A lost match from its beginning to its end, six moments of the twenty seconds](../design/shots/story-run.jpg)

![The page, at the moment where it was lost](../design/shots/story-lost.jpg)
