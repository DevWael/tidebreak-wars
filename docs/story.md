# The story of a match

Who has lost wants to know where. Who has won wants to see it again. So the whole match runs by on its coast in twenty seconds, seen from above: the sea rises and falls, bases grow, armies are bodies that flow together, attacks are arrows, and what fell stays as a shadow.

It only reads the tape of the match. Rules, fingerprints, records, saves and replays are the same with and without it.

## Where it lives

The table at the end had a line with up to six signs that all looked alike, a large picture of one unit, and up to six keys. None of it said where the match was lost.

- **On the table the small map takes the place of the unit's picture.** It runs by once, by itself. A press opens the page.
- **The line on the table keeps at most four signs.** The one where the match turned is golden and larger.
- **The unit of the match and the key Film moved to the page.** So the table has one key less, and no name and number beside the map.
- **Whoever has lost a match with a base sees one line more:** what destroyed most of his army, by its price, and the unit of his own that answers it (`src/Film/Bane.cs`, `src/Rules/Counters.cs`). Nothing is shown when fewer than five units fell or when no one thing took a fifth. The answer is no list in a file: up to twelve candidates that look good on paper fight it out against it, for the same money, beside the drawing, which takes about half a second. Paper alone said that riflemen beat skiffs; they lose. Ships and jets are judged on paper, because the trial is on land.
- **On the page of replays** a press on the picture of the map opens the same page for that match.

## The page

| Part | What it shows |
| --- | --- |
| The map | The match at one moment. A golden ring closes on the place where it turned |
| The line below it | How strong each side was. Between the own line and that of the strongest enemy lies the colour of who had more. Gold on its ground: money that lay unused |
| Beside it | Up to three things that were different in this match |
| Watch | This moment as a replay. From there Esc leads back to the same moment |
| Play from here | The match goes on from this moment, and this time one may do better |

Any moment can be held: press or pull the line, the arrow keys, or the cross of a controller. Space or a press on the map lets it run on. After its end it goes back to the moment where it turned and rests there. Enter is the golden key, W is Watch.

What a side still had when it was out vanishes with it and does not count as lost. A side that is out has a cross in its own colour on the line. Whoever fell before the end always sees his own.

## Play from here

A replay has only the orders, and nobody thinks in it. So `src/Saves/Comeback.cs` plays the match once more with computers that think, and only the player's orders come from the tape. The fingerprint of each minute must be the one of the match. Only as far as that is proven can the key be pressed; until then a golden line on it grows.

- The match stands still until the first order.
- It counts nowhere: no record, no medal, no war. It cannot be saved. It has a replay and a story of its own.
- The key is only there where one person played against computers. Not in missions, a war, matches together, or a match that still goes on. When the own side is out, nobody can play on.

## What it finds

- **The turning point** (`src/Film/Tipping.cs`). For each minute: how much further ahead the winner was after it and stayed for good, how much of the enemy's strength was gone, and how open the match still was before. The product decides, and somebody must have fought in that minute. A base that burns when all is over turns nothing. Money counts as strength, or whoever builds first looks stronger. **In a match about vents** the line shows the points and the map the vents, and it turned where the winner took the vents that gave him the race.
- **The unit that did the most:** by the worth of what it destroyed.
- **The kind that died for nothing:** at least four fell, they were an eighth of all that was lost, and they destroyed less than a quarter of their own worth.
- **Unused money:** at least 4,000 for a minute or longer, a sixth of what stands in the field, and clearly more than the enemy left lying.
- What did not differ is not shown. There is no advice.

**A match that can still be continued** shows only what the own side saw, and no turning point. An attack begins where the enemy was first seen, and a false unit looks like a real one: the line has the enemies as far as they were known.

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

## Is it the right moment?

30 new, decided matches of computers were played after the rule was finished. A reader who did not know its answer got them as curves with their fights, and said between which seconds each one turned.

| | Of 30 |
| --- | --- |
| The game says a moment inside the span that the reader named, or at most 40 seconds beside it | **22** |
| Also counting the second moment that the reader found nearly as good | 29 |
| A moment chosen by chance would be right in | about 4 |

Where the reader was sure it was 9 of 10, where unsure 5 of 9. The one real miss is a match that the game says turned 6 seconds before its end. The reader was a language model and not a player, and saw no picture of the match. The rule for vents has no such proof.

`dotnet run -c Release --project src/SpeedTest -- story FOLDER` reads the tapes of a folder, `tools/story_sheet.py --blind` makes the sheets.

## What it costs

Measured on a computer with four processors and no graphics card.

| | |
| --- | --- |
| The running match | nothing: it begins when the match is over |
| Noting it, for a match of 14 minutes | 0.01 to 0.04 s of the 5 to 7 s that the film needs anyway, beside the drawing |
| The map, for each picture | 0.2 ms of the processor with two sides, 0.6 ms with eight |
| To be able to play on, for a match of 14 minutes | 6 to 8 s beside the drawing, only while the page is open, and 55 MB, never more than 120. It is given back when the page is closed |
| The way to a moment | about half a second behind the loading screen |

## Open

- What the map costs a graphics card was not measured on a real one.
- A mission has a result of its own, without the small map. From the page of replays it has a story like every match, and nobody can play on from there.

![A lost match from its beginning to its end, six moments of the twenty seconds](../design/shots/story-run.jpg)

![The page, at the moment where it was lost](../design/shots/story-lost.jpg)

![Three sides in one match: the own one, in blue, falls behind in the second half](../design/shots/story-sides.jpg)
