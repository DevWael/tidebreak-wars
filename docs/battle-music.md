# The music of the battle

For builders and for whoever makes music. The music tells what happens in the match, and it tells it on a bar line. The picture: [battle-music-line.jpg](../design/shots/battle-music-line.jpg), one match of 30 minutes.

| File | What it does |
| --- | --- |
| `data/game/music.csv` | The six pieces in numbers: tempo, first bar line, key, and what each part is good for |
| `src/Film/Music/Passage.cs` | Reads the table |
| `src/Film/Music/Sense.cs` | Looks at the match once a second: fights, losses, armies on their way, the sea, the night |
| `src/Film/Music/Conductor.cs` | Decides what the music tells. It is slow on purpose |
| `src/Film/Music/Band.cs` | Chooses the bars, joins them, opens and closes the filter, leaves silence. It makes no sound |
| `game/BattleMusic.cs` | Gives the voices of the band to the engine |
| `game/Battle.Music.cs` | One line for each tick: what the side of the player knows |
| `tools/sounds/score.py` | Measures the pieces, makes the layers, mixes a line without the game, draws its picture |

Menus, victory and defeat are still in `game/Music.cs`. A film has its own music ([film.md](film.md)).

## What it tells

| | When | What one hears |
| --- | --- | --- |
| Build | Nothing happens | The calm parts of a calm piece, soft. The filter opens as the base grows |
| Scout | An enemy is in sight, or own units are far from home | The same piece with its tune, open |
| Night | It is dark, and nothing else happens | The sparest parts, soft and dark, over a long low tone |
| Sea | The sea comes, for 75 seconds at most | The music goes under water, and comes up again with the sea |
| Comes | An attack is on its way: enemies who come nearer, or the own army before an enemy's base. A wave of survival | Only the low end of a battle piece, with drums |
| Fight | Shots and losses | The filter opens on the next bar: **the same bars go on**, now with everything |
| Ahead | Every enemy has lost his main building, or little is missing in the score | The part of Hotrock in which the key goes up |
| Great | Much more is lost than is usual in this match | The strongest bars, and big drums |
| Brink | Two thirds of the base are gone | The dark break of Ready Aim Fire |
| Giant | A giant wakes, fights or falls | The orchestra, which plays only here and for big weapons |
| Weapon | A big weapon is on its way or works | Only the drums of the orchestra, softer: the alarm is louder |
| Last | One minute is left | The quick piece at its strongest |
| After | Something great is over, or a fight goes on and on | Nothing. Only the sea, for half a minute |

A calm piece ends after about two minutes, and 24 seconds without music follow.

## Rules that it keeps

`tests/Rules.Tests/MusicTests.cs` and `--soundtest --music` look at each of them.

- **Only on a bar line.** A calm change waits for the end of four bars, an urgent one takes the next bar.
- **At least 20 seconds between two changes,** 28 on the way down, and 32 before it goes back to what was there before. What is calm and was left does not come again within a minute.
- **No two pieces are loud together.** They change within 0.06 seconds, at 71% each.
- **It knows only what the player can know.** Whoever comes through the fog unseen is not heard. The view of the side decides (`TeamView`). In a replay it is the view that is chosen there.
- **It reads and changes nothing.** A match with it has the same fingerprint.
- **Speech, warnings, volume, pause, the switch:** as before. The music still makes room when somebody speaks, because its two decks go through the channel `Music`.
- **One gets used to a long war.** What is a great battle is measured by the last three minutes. A fight that does not grow gets a breath after 140 seconds.

## How bars are joined

The pieces keep their tempo exactly, from the first bar to the last. 0.3 seconds before a bar line the next bars begin silently, at the place that brings their first beat onto that line. The place of the piece that is heard is the only clock. The engine can mix between two questions, so a few pictures later the distance is measured again and repaired while it is still silent.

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

@@NUMBERS@@

## Only an ear can decide

1. **The blow** when it goes up. Is it deep and large, or does it sound made?
2. **The big drums** under a great battle. Do they push, or do they get in the way of the drums of the piece?
3. **The long low tone** at night and under a big weapon. Its key fits by the numbers.
4. **The sea:** the music goes under water and comes up again. A good idea, or a fault of the loudspeaker?
5. **From one piece to another,** for example from Surf Inspector to Hotrock. The beat is right. Is it music?
6. **Silence after a great battle.** Too long, or just right?

If a layer is bad: put its number in the list `Styles` of `Band.cs` to 0 (`Drums`, `Low`, `Blow`), and it is gone.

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
- **Calm is softer than it was,** by about 6 dB. Before, everything was equally loud, and a battle could not be more than what was there before it.
- **The orchestra is kept for the largest things,** so that one knows it after two matches.
- **The time of the player counts** and not that of the match: at 4 times the speed it does not change 4 times as often.
