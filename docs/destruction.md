# Things break like things

Buildings, ships, vehicles, aircraft, houses, bridges, trees and the ground break, burn and sink. All of it is only for the eye: no rule knows of it, and the fingerprints, saves and the balance are the same as before.

## What one sees

| What | How it breaks |
| --- | --- |
| A building that is hit | Below 75% health it gets cracks and soot, below 46% pieces of the roof and the walls fall off and it burns, below 24% more of them, and chimneys and masts lean. A repaired one is whole again |
| A building that is lost | Walls tip outwards and the roof sinks in, from the side of the last blow to the other. High ones topple. Domes burst. Chimneys fall together with the roof and break where they hit. The crane of a dock falls into the harbour. The dock of a giant takes the unfinished giant with it. A power plant ends in arcs of light, everything with fuel in balls of fire. Dust rolls away over land and sea, and for half a minute it burns in the rubble |
| Ships | Of three ships one lists and breaks in two, one rolls over, keel up, and one fills at one end and stands upright for a moment before it slides down. In shallow water the wreck lies on the bottom and looks out, and the ebb shows more of it. Foam, rings, and burning oil that drifts and lights the waves at night |
| Vehicles | A part of them loses the turret at once, others burn first until the ammunition goes, the rest only burns. Hatches and wheels fly and are soon gone, so that nobody has to look for his units between them |
| Aircraft | A wing or the rotor comes off, the rest goes down in a spiral and ploughs into the ground or the sea |
| Houses, bridges, trees | Houses fall to pieces like buildings. The spans of a bridge sag, break and drop one after another. Trees bend in a shock wave, fall away from a blast and lose leaves, and some burn as they stand and stay black: [nature.md](nature.md) |
| The ground | Craters that fill with the sea and stay as puddles, burnt earth that glows for some seconds, melted snow |
| The great weapons | Each has a light, a shape and a trace of its own. The nuclear blast throws hard shadows, bends every tree, pushes the sea, opens a ring in the clouds and leaves a mushroom that spreads for half a minute |

**Camera shake** can be switched off in the settings, beside "Bright flashes". Then nothing shakes, the great weapons neither.

**A command building, a plant and a foundry, 0.4 to 11 seconds:**

![A command building, a plant and a foundry, 0.4 to 11 seconds](../design/shots/destruction-buildings.jpg)

**Hit twice, then lost:**

![Hit twice, then lost](../design/shots/destruction-wounds.jpg)

**Tanks, trucks and two aircraft:**

![Tanks, trucks and two aircraft](../design/shots/destruction-vehicles.jpg)

**Five ships:**

![Five ships](../design/shots/destruction-ships.jpg)

**Houses of a village:**

![Houses inside an old fort](../design/shots/destruction-houses.jpg)

**A bridge:**

![A bridge](../design/shots/destruction-bridge.jpg)

**The nuclear blast at night:**

![The nuclear blast at night](../design/shots/destruction-nuclear.jpg)

**The beam, and a bridge behind it:**

![The beam, and a bridge behind it](../design/shots/destruction-beam.jpg)

**The wall of water:**

![The wall of water](../design/shots/destruction-wave.jpg)

**The docks of the giants, with an unfinished one in them:**

![The docks of the giants, with an unfinished one in them](../design/shots/destruction-docks.jpg)

**A giant falls into the sea:**

![A giant falls into the sea](../design/shots/destruction-splash.jpg)

**New vehicles, ships and aircraft. No line was written for them:**

![New vehicles, ships and aircraft](../design/shots/destruction-new-models.jpg)

**A battle from the normal height:**

![A battle from the normal height](../design/shots/destruction-battle.jpg)

## Decisions

- Small things stay small. A tank makes one ball of fire and one thread of smoke; large dust, a shock wave and shaking are only for large buildings, ships and big weapons. Lost units still make no sound.
- Ruins stay 48 s, those of houses 75 s, wrecks of ships 55 s, those of vehicles 26 s. Then they go into the ground. Where somebody builds again they go at once, and nobody is stopped by them: they are not in the rules.
- A loaded match shows no ruins, craters or oil: they are gone within minutes anyway, and a save stays small. Badly hit buildings have their holes at once, and so do those that a scout finds in that state.
- A replay begins anew with each jump, like a loaded match: no ruins, tracks or fallen trees come along. At its end the match stands still, but the picture goes on for 8 s, so that the last building falls before the eyes of all.
- The size of a crash follows the size of the aircraft. A drone burns for 4 s, the others for 13.
- Fog: something breaks only for who saw it happen. Dust and small pieces show only where somebody sees now.
- Three things shake the view: strikes, giants and ordinary explosions. They are not added up, the strongest one is felt.
- No strobes. Flashes fade, fires breathe slowly. Without "Bright flashes" the light of the nuclear blast is a quarter as strong, and the rest of the picture hardly gets darker.

## How it works

1. **`CutModel`** cuts the model of a type when the first of them is seen, beside the game. What is joined in the file stays together when it is small; walls and roofs are cut along ragged lines and get an edge as thick as a wall; whatever turns or slides is a piece of its own; what is high and thin is a chimney. So a new model needs no line anywhere.
2. **`Collapse`** works out the way of every piece once, when the thing breaks, also beside the game: boxes that fall, turn, hit the real ground and come to rest, and before that go with what carries them (a falling tower, half a ship, a spinning aircraft). `Ruin` names the ways to break; a new one is a method there.
3. **`Breakage`** puts that into a layer of one stack of pictures, and the graphics card reads from it where each piece is. A thing that breaks is one drawing. The paint is the shader of the whole model with some lines added when the game starts, so ruins always wear what the building wears. It looks for the names `burnt`, `hurt` and `unlit`; the self-test tells when somebody renames them.
4. **`Plumes`** are dust, fire and small pieces whose whole life is known at their birth: two lists of a fixed length that the graphics card moves.
   What falls into the sea throws up water that is drawn out along its way, white in the sun and blue-green in its own shade; `Surge` is one stretch of a giant that falls flat.
5. **`Scars`, `WaterMarks`** are craters and burnt earth, rings, foam and oil. **`Shock`** tells trees and sea of the two strongest blasts. **`Scenery.Trees`** fells trees.
6. **`Battle.Breaking`** decides what breaks how, and what burns with it.

## Limits

| What | At most |
| --- | --- |
| Things in pieces at the same time | 28, 48 or 64 by the setting Effects; the oldest vehicle goes first, buildings and ships last |
| Damaged buildings with holes | 14 |
| Pieces of one thing | 48 |
| Puffs and small pieces | 1,800 and 700 |
| Craters, burnt places | 160, 70 |
| Rings, foam, burning oil | 64, 36, 14 |
| Trees that fall at the same time | 50, 110 or 180 by the setting Effects |
| Working out how things fall | two at the same time, so that the rules never wait behind hundreds of losses |

## Measured

December 28, 2026: the battle of the speed test, 300 units on Wadden Sea at High, 24 seconds long, without a graphics card on four processors. The same units die in the same seconds before and after.

| | Before | After |
| --- | --- | --- |
| Drawings in a picture | 1,984 to 2,113 | 2,004 to 2,133: 20 more, all the time |
| Triangles, million | 2.06 falling to 1.45 | 2.09 falling to 1.80: wrecks stay in the picture |
| Work of the game in a picture | 14.2 to 16.2 ms | 12.5 to 16.7 ms: no difference that can be told from chance |
| Preparing the drawing | 1.8 to 2.1 ms | 1.8 to 2.1 ms |

The same battle with two giants, one of which falls: 2,165 to 2,235 drawings instead of 2,016 to 2,145, 2.09 to 2.24 million triangles instead of 1.80 to 2.09, and 14.1 to 16.3 ms of work instead of 12.7 to 15.9.

240 tanks lost in one moment cost at most 3 to 5 ms of one picture. **Not measured:** the time of a real graphics card, above all for thick smoke that fills the screen and for the shadows of the nuclear light. `--speedtest --heavy` with `--fixed-fps 30` measures the battle again, with `--giants` the one with giants.

`PARTS=breaking tools/selftest.sh` breaks all models in all ways and loses 240 tanks in one moment.

**For pictures:** `tools/stage.sh ... "--wreck=SECONDS,NUMBER;..."` destroys units of `--units` by their number in the list, `SECONDS,NUMBER,PERCENT` only takes so much of their health. `--marks=` leaves craters, burns, rings, foam and oil (see `Battle.Ground.cs`), and `--no-dust` shows the pieces alone. `--film=FOLDER` takes a strip of a great weapon or of a falling bridge (see `Film.cs`), with `--replay` of what jumps in a replay do. `--fog` on the stage hides what player 0 does not see.
