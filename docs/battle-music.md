# The music of the battle

For builders and for whoever makes music. The music tells what happens in the match, and it tells it on a bar line. The picture: [battle-music-line.jpg](../design/shots/battle-music-line.jpg), one match of 30 minutes.

| File | What it does |
| --- | --- |
| `data/game/music.csv` | The six pieces in numbers: tempo, first bar line, key, and what each part is good for |
| `src/Film/Music/Passage.cs` | Reads the table |
| `src/Film/Music/Sense.cs` | Looks at the match once a second: fights, losses, armies on their way, the sea, the night |
| `src/Film/Music/Conductor.cs` | Decides what the music tells: chapters, and the drums over them. It is slow on purpose |
| `src/Film/Music/Band.cs` | Chooses the bars, joins them, opens and closes the filter, leaves silence. It makes no sound |
| `game/BattleMusic.cs` | Gives the voices of the band to the engine |
| `game/Battle.Music.cs` | One line for each tick: what the side of the player knows |
| `tools/sounds/score.py` | Measures the pieces, makes the layers, mixes a line without the game, draws its picture |

Menus, victory and defeat are still in `game/Music.cs`. A film has its own music ([film.md](film.md)).

## What it tells

The player should feel a few chapters in a match and no jumble. A chapter:

| | When | What one hears |
| --- | --- | --- |
| Build | Nothing happens | The calm parts of a calm piece, soft. The filter opens as the base grows |
| Scout | An enemy is in sight, or own units are far from home | The same piece with its tune, open |
| Night | It is dark, and nothing else happens | The sparest parts, soft and dark, over a long low tone |
| Sea | The sea comes, for 80 seconds at most | The music goes under water, and comes up again with the sea |
| Comes | An attack is on its way: enemies who come nearer, the own army before an enemy's base, or a wave of survival | Only the low end of a battle piece, with drums |
| Fight | Shots and losses | The filter opens on the next bar: **the same bars go on**, now with everything |
| Ahead | A fight, and every enemy has lost his main building, or little is missing in the score | The part of Hotrock in which the key goes up |
| Brink | A fight, and two thirds of the base are gone | The dark break of Ready Aim Fire |
| Giant | A giant wakes, falls, or is in sight, for 75 seconds at most | The orchestra. It plays only here |
| Last | One minute is left in the score, at the harbour or in a goal of a mission | The quick piece at its strongest |
| After | Something great is over, or it was loud for 150 seconds (240 in the middle of a great battle) | Nothing. Only the sea, for 45 seconds |

Over a chapter, without a change of the music:

- **A great battle** brings the big drums and the strongest bars. It is one when much more is lost than is usual in this match.
- **A big weapon** on its way is a deep blow and a long low tone, also over silence. The music gives way by 2 dB: the alarm is louder.

A calm piece ends after about two minutes, and 40 seconds without music follow. After every rest another piece begins.

## Rules that it keeps

`tests/Rules.Tests/MusicTests.cs` and `--soundtest --music` look at them.

- **Only on a bar line.** A calm change waits for the end of four bars, an urgent one takes the next bar, or the one after a join that has begun already.
- **A chapter stands for a minute.** Only a giant, the last minute, the first attack on the own base, and the fight that was announced by Comes may follow after 20 seconds. What was left does not come back within 45 seconds, a calm one not within 150. The drums stay for 40 seconds at least.
- **No two pieces are loud together.** They change within 0.13 seconds, at 71% each in the middle.
- **It knows only what the player can know.** Whoever comes through the fog unseen is not heard. The view of the side decides (`TeamView`). In a replay it is the view that is chosen there. Whoever is out and watches hears everything, as he sees everything.
- **It reads and changes nothing.** A match with it has the same fingerprint.
- **Speech, warnings, volume, pause, the slider:** as before. The music still makes room when somebody speaks, because its two decks go through the channel `Music`.

After a match is loaded, or a jump in a replay, it knows the match only from there on: a main building that fell before does not count for Ahead.

## How bars are joined

The pieces keep their tempo exactly, from the first bar to the last. About 0.3 seconds before a bar line the next bars begin silently, at the place that brings their first beat onto that line. The place of the piece that is heard is the only clock. The engine can go on while the place in the file is looked for, so the distance is measured in every picture after that, and the silent bars run a little faster or slower until they fit.

Most joins stay in one piece. From one piece to another the tempo changes on the line, and going up a deep blow covers it. Each calm piece has a partner in a key that is near.

## Measured

Pieces, over all their bars:

| Piece | Tempo | Bar | Key | Good for |
| --- | --- | --- | --- | --- |
| Happy Bee - Surf (`calm0`) | 122 | 1.967 s | C | Calm, tune |
| Surf Inspector (`calm1`) | 120 | 2.000 s | E | 28 bars of nothing but bass and drums |
| Kool Kats (`calm2`) | 113 | 2.124 s | D minor | Calm, tune, two spare parts |
| Hotrock (`fight0`) | 128 | 1.875 s | E minor, F from bar 68 | Fight, great, ahead |
| Ready Aim Fire (`fight1`) | 172 | 1.395 s | A minor | Fight, great, break |
| Volatile Reaction (`fight2`) | 88.57 | 2.710 s | B minor | Brass, and twice 8 bars of drums alone |

The match in the picture (2 against 2, 30 minutes, with giants and big weapons), and the same match with the music as it was. The old music followed the fighting near the view; here it is given the fighting of the whole match.

| | Before | Now |
| --- | --- | --- |
| Loudness over the whole match | -18.1 LUFS | -20.3 LUFS |
| Calm, and a great battle | -18 and -18 | -24 and -17 |
| Silence | 0% | 18% |
| Loudest 3 seconds | -16.5 | -16.3 |
| Joins | a cross-fade of 2.2 s, anywhere in a bar | 67, all on a bar line. The first beat comes 8 ms after the line, nine of ten between -12 and 23 ms. The quietest moment at a join is 4 dB below the bars around it, at worst 11 dB, and that is a stroke with a rest after it, as the piece has it |

In the game, from what leaves it: bars that are joined were 3 ms apart at most, the average picture took 0.04 ms, and a tick less than 0.1 ms. The picture in which a piece begins takes 3 to 7 ms once on the test machine: the engine looks for the place in the file. It was the same before when a piece began, and it happens a few times a minute.

## Only an ear can decide

The five questions for the owner are in [sound.md](sound.md#for-the-ear-of-the-owner). If a layer is bad: put its number in the list `Styles` of `Band.cs` to 0 (`Drums`, `Low`, `Blow`), and for a great battle and a big weapon the 1 in `Fade`, and it is gone.

## A new piece

Its tempo has to stay the same from the first bar to the last (`tools/sounds/beats.py` tells). Write its parts into `PIECES` in `tools/sounds/score.py`, then `score.py table`, and name it in `Pairs` in `Band.cs`.

    dotnet run -c Release --project src/SpeedTest -- music 2v2 Medium from=3 giants bars line=/tmp/line.txt      the line of a match, in words
    python3 tools/sounds/score.py picture /tmp/line.txt /tmp/line.png       the same as a picture
    python3 tools/sounds/score.py mix /tmp/line.txt /tmp/mix.ogg from=560 for=120 sea      two minutes of it to listen to
    $GODOT --headless --path game -- --soundtest --music                    the real thing, as it leaves the game

## Decided

- **No new setting and no text.** The slider for the music is enough.
- **The pieces are not touched.** Only how they are played is new. The layers are files of their own, made by `score.py layers` out of nothing, without recordings: together 0.6 MB.
- **The music follows the whole match** and no longer only what is near the view: one should hear that something comes while one looks somewhere else.
- **Calm is softer than it was,** by 5 to 8 dB. Before, everything was equally loud, and a battle could not be more than what was there before it.
- **The orchestra is kept for giants,** so that one knows it after two matches.
- **The time of the player counts** and not that of the match: at 4 times the speed it does not change 4 times as often.
