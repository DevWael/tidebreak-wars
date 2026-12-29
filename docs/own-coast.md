# Your own coast: a map from strokes

The player draws with a thick brush, and the game makes a real coast out of it, with bays, beaches, cliffs, roads, villages, forts and a tide. Ten strokes, and one plays on one's own island. A friend gets it as a short word.

![Ten rough strokes, and the coast that the game made of them at low water and at high water](../design/shots/own-coast-first.jpg)

![A battle on that coast, north of its citadel at low water](../design/shots/own-coast-3-battle.jpg)

![The page: a coast on it, with everything that stands there](../design/shots/own-coast-page.jpg)

![Islands without a way between them, and what Repair makes of them](../design/shots/own-coast-repair.jpg)

## What the player sees

**Own coast** is a map in the window of the coasts, behind the name of the coast on the set-up, beside New coast. The first press opens the drawing page. Later it takes the coast that was chosen last; COASTS shows all of them, DRAW opens this one.

| On the page | What it does |
| --- | --- |
| Deep sea, Low ground, High ground, Cliff, Wood | The brush. The row below is its size, and so is the wheel. The right button is always the sea |
| Start place, Fortress, Small fort, Village | A click puts it down. Everything can be moved with the mouse, vents and salvage too. A right-click takes it away |
| The five squares | Alone, or the same for everybody: left and right, above and below, turned by a half, turned by quarters |
| Land | Seven climates. The dice keep the drawing and give it other bays, rocks and trees |
| Low water, High water | The sea comes and goes |
| Repair | Only there when something is wrong |
| Copy code, Paste code | To a friend, and from one |
| New | An empty sea in three sizes, a new coast by its number, or one of the seven big maps |

Keys: 1 to 9 are the tools, Space the sea, Ctrl+Z and Ctrl+Y back and forward. A controller draws while A is held.

While the hand moves, the strokes look like land at once. About half a second after it rests the game begins with the real coast, which then grows out of the strokes in the same place. Everything is kept by itself.

**With friends:** at the table of a match together the host always finds Own coast among the maps. It is the same key as on the set-up: without a coast it leads to an empty paper, else it takes the last one, and a second press opens the list. The page for drawing lies over the table there (`TogetherScreen.Own.cs`), so the session goes on: the friends keep their chairs, and nothing can begin before the host is back. A coast with too few places for the persons at the table stays on the shelf and is locked in the list. Every computer makes the land out of the drawing, and nobody can start before all have the same (docs/together.md).

How the drawing travels:

- The host sends it once to everybody, as a message of its own (`Word.Drawing`), before the first table or set-up on it. Whoever comes later, or comes back in a new program, gets it first. A new host sends it again to the others.
- The table and the set-up only carry a card: `Own Coast #` and 16 signs, a print of the drawing. The table is told again with every click, and a drawing can have 6000 letters. The name is not in the card, because the drawing brings it.
- A drawing of more than 6000 letters or one that cannot be read is refused, and so is a card that does not belong to the last drawing that came.
- Everybody puts the full title back at once. So a save or a replay of a guest carries the whole coast.

**An empty paper needs no word:** a brush draws a ghost of a coast on it until the mouse comes.

## What is wrong is shown and never forbidden

- **A red line:** tanks never get from here to there. One can still play: hovercraft and ships do.
- **A red start:** it has no sea, an enemy much nearer than others have, or much less land.
- **Repair** draws the missing ways and channels as strokes and moves start places. When moving a start a little does not help, the places that the player has chosen go and the game looks for others. A start that has little land everywhere gets land around it. It is one step and can be taken back. When it can do no more its button goes, the place sends out red rings, and a small sign beside it says what to do: move this start, or draw this another way.
- **What is drawn can always be played.** Starts, harbours, ramps, vents and salvage are found on any land; in the open sea each base gets its own hill. Only one thing is changed without a question: where hills shut somebody in completely, the game opens a pass, because such a match would never end.

## How it is made

| Step | File in src/NewCoast/Own | What it does |
| --- | --- | --- |
| Drawing | `Drawing.cs` | Strokes, and what stands on them. Null means: the game lays it |
| Paper | `Paper.cs`, `Below.cs` | The kinds of ground in cells of 4 m, and what lies under the first stroke |
| Layout | `Layout.cs` | Starts, harbours, ramps, forts, villages, roads, on squares of 16 m |
| Land | `Raise.Own.cs` | The strokes become heights. From there on it is `Raise.cs` of the new coast: shores, rain, creeks, fields, woods |
| Judge | `Judge.cs` | Vents and salvage where all have the same way to them; what is wrong; how to put it right |
| Coast | `Coast.Own.cs`, `OwnCoast.cs` | A coast like any other, and its title |
| Code | `Code.cs` | The drawing as a word |

In the game: `OwnScreen.cs` and `OwnScreen.New.cs` (the page), `OwnPaper.cs` (hand, steps, marks), `own_paper.gdshader` (strokes, land and sea in one picture), `OwnMade.cs` (the work beside the drawing), `OwnShelf.cs` (`user://own`, one small text file and one picture for each), `SetupScreen.Own.cs`, `MatchChoice.Own.cs`, `Main.Own.cs`.

## One drawing, one land, for ever

- The title of the map is `Own Coast CODE`, and the code is the whole drawing. So a save, a replay and a film carry the coast with them, also when it is changed or deleted. Nobody sees the code there: the name in the drawing is shown.
- The code has letters and digits only. Strokes are written, not land, each number with as few bits as those before it let one expect. The last byte tells a damaged word from a whole one, in 255 of 256 cases.
- **Whoever changes what comes out of a drawing raises `OwnCoast.Version`**, and also whenever `Coast.Version` goes up. `OwnCoastTests` holds the prints of seven drawings. Colours and plants are free.
- As for the new coast only whole numbers, roots and floor are used, and a test looks for anything else.
- The big maps under a drawing are areas from `data/coast/below.bin`, read once from the maps. When such a map changes, the drawings on it stay.

## Decisions

- **The game lays everything that the player does not.** Nobody has to put down eight starts and twenty vents before the first match. As soon as he moves one, all of that kind are his.
- **Limits are wider than for a new coast.** A player may want it wild. A start is red when its nearest enemy is nearer than 68% of what is usual on this map, or when it has less than 55% of the usual land.
- **A fleet that is shut in at low water is no fault.** It was one at first, and then all the big maps were red.
- **A ford is a brush that only the game has:** tanks wade there at low water, and ships pass at every time. So a repaired way for tanks shuts no fleet in.
- **The right button is the sea** and takes away what was painted. A rubber of its own would have been the same thing twice.
- **No key to save.** An empty paper is not kept.
- **Repair changes only what is wrong,** and never the strokes that are there.
- **A drawing without a name** is called "Own coast" everywhere.
- **At most 400 strokes, and a code of 6000 letters.** Strokes that are covered completely go when the paper is full, and when a code is copied if the land stays the same. What nobody could read again is not taken: "The paper is full".
- **Each paper has steps of its own.** Going back never leads into the coast that lay there before; that one is on the shelf.
- **Vents and salvage that were moved belong to that number of starts.** With another number the game lays them anew.
- **COASTS shows the newest 400.** Older files stay on the disk.
- **The harbours were round pools at first and looked punched out.** Now each has arms and a creek of its own. Rocks and woods lose the round edge of the brush, and rock stands in the sea as a cliff.

## Measured

On four processors, without a graphics card, December 28, 2026. The times were taken while other work was running.

- **Twenty drawings** (`src/SpeedTest/OwnSamples.cs`), among them nothing but sea, one lake, only islands, a snake, nothing but hills, a wall, a scribble. Two matches of computers on Medium on each, everybody for himself, at most 60 minutes: both ended on 17 of them. On the other three four matches each ran up to two hours: all ended on the snake (55 minutes on average) and on the scribble (48), and three of four on six starts in a row (34, 66 and 104 minutes).
- **The land** takes 1 to 5 seconds, its picture 1 to 2 more.
- **The code** of ten strokes has 125 letters, those of the twenty drawings 21 to 125, a big map without strokes about 55. After Repair they had up to 183. Drawn long it grows: made-up strokes of 100 to 600 m gave 555 letters for 50, 1067 for 100, 2078 for 200 and 4085 for 400 (`own long`). Some messages take no more than 2000. The length is shown when the code is copied, and it is golden above that.
- **Repair** puts all 7 drawings with faults right, in 3 to 17 seconds, and 73 of 74 scribbles made by chance, in 3 to 11 seconds. Medium computers played two matches on each of ten repaired coasts, all against all: all 20 ended, after 20 to 73 minutes, and units were stuck for 0.3 to 0.7% of the time.
- **The page** needs 1.4 ms for a picture, and 1.8 while the land is made; one in a hundred then takes 50 ms, the longest 110. This is the work of the processor alone, without a graphics card. While the hand draws, the maker rests. The longest picture during six strokes was 6 ms.
- **The paper** asks at most 50 times for a point of a picture, and the budget test keeps it there. It was over 100 at first.
- **To leave processors free for the page** was tried and is gone: the land took nearly twice as long, and the longest pictures were as long as before.
- **Memory:** a coast of 1600 m needs 190 MB with its picture. A test sees that the page gives every one of them back.

## Tools

- `dotnet run -c Release --project src/SpeedTest -- own [FOLDER] [only=3,4] [repair]`: the twenty drawings, their pictures, what is wrong. `own titles` gives their titles for `teams "map=..."`, `own under` begins on all big maps, `own memory` weighs, `own long` measures codes, `own below data/coast/below.bin` reads the big maps anew (that changes the land: raise the version).
- `PARTS="own own-match" tools/selftest.sh`: draws with the mouse, repairs, copies, plays, saves, deletes.
- `PARTS="own own-faults own-high own-new own-empty own-start own-all" tools/screens.sh FOLDER`: pictures of the page.

## Not reached, not proven

- Repair leaves one of 80 made-up scribbles red (a start in a corner). It says so there.
- Computers do not always end a match on six starts in a row as they are drawn there, with two harbours that have no way to the sea: one of four was still open after two hours. The game marks both starts red, and Repair gives them a sea. Both matches tried after that ended, after 33 and 73 minutes.
- No bridges, and no brush for rivers: a thin stroke of deep sea is one.
- The pictures in a second were not measured with a real graphics card, and nobody has judged the feel of the brush by hand.
- While the land is made a few pictures take up to a tenth of a second. The likely reason is the memory that the maker asks for, but that is not proven.
- A real Mac has not compared its land yet. Nobody has tried a real controller.
