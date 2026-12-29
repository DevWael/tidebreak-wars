# The film of a match

After a match the game shows a film of one or two minutes about that very match. The key **Film** is on the page of the story ([story.md](story.md)), which opens from the result, and beside every replay. Any key, a click or a button of the controller ends it and leads back. How the match itself ends, and the table with its moments: [first-last.md](first-last.md).

It is made from the tape of the match (docs/replays.md) and never changes anything: no rule, no fingerprint, no record, no save. Nothing of it is kept, it is made anew each time, and the same tape always gives the same film.

## How a film goes

1. **The opening, 7.6 s.** Home, before the first shot. Only wind and sea. A computer that has a voice says its greeting, with the line below.
2. **The title**, on the first beat of the music: what kind of battle it was, the place, the flags with the colours of the teams under them. Where nothing was lost it says "Before the storm".
3. **Up to six scenes**, in the order of the match, with cuts on the bars of the music. One of them is the great moment: there the time nearly stands still. How they come together runs in quick time.
4. **The last blow** falls on the last chord. The camera rises, the music of victory or defeat begins, and the word with who won and how long it took. A match that nobody finished ends with its name and "Not finished".

Between two scenes the picture is black for a moment. Inside a scene the cuts are hard.

## Who does what

| File | What it does |
| --- | --- |
| `src/Film/Scout.cs` | Watches the whole tape once and writes down losses, victories, big weapons, giants, landings, escapes from the sea, bridges, great waves |
| `src/Film/Editor.cs` | Chooses the scenes, the great moment and the kind of battle |
| `src/Film/Score.cs` | Chooses the music and where it sets in, and deals its bars out to the scenes and shots |
| `game/FilmWork.cs` | Does all this beside the drawing, rehearses every scene and keeps the match at its beginning |
| `game/FilmTake.cs` | The rehearsal: where everybody is in every moment of a scene. `FilmSet` knows how high everything is around it |
| `game/FilmDirector.cs` | Makes shots: tries up to some hundred places for the camera and takes the best |
| `game/FilmShot.cs` | One shot: a way for the camera, and how fast the time goes |
| `game/FilmShow.cs` | Shows it. The music is the clock |
| `game/FilmPage.cs` | Bars, black, title, the line of the enemy, the end |
| `game/Battle.Film.cs`, `Terrain.Film.cs` | A battle without anything that only helps a player, and the light of a film |
| `game/Main.Film.cs` | The ways there and back |

The rules for choosing are whole numbers without chance and have tests: `tests/Rules.Tests/FilmTests.cs`.

## Decisions

- **The film is played, not recorded.** Each scene is the real match, loaded at its beginning like a save. So it is as sharp as the screen, and needs no disk.
- **It is worked out while the result is read.** From the list of replays a loading screen shows how far it is. It begins when three scenes are ready, the others follow.
- **A moment is worth what was destroyed there,** and more when both sides lost something. A giant that falls is worth more than any battle, and a base where one building after the other goes down more than its price. A second scene of the same kind, at the same place or in the same part of the match is worth less. That gives the arc. Two scenes are at least 20 seconds of the match apart.
- **A giant falls for eight seconds, and the film gives it all of them.** The camera stands low, sees it past those who shoot at it, and goes down with it from the side or from where it falls to. A fall in the last 20 seconds is the end of the film.
- **A short match has a short film:** two scenes for the first 45 seconds, eight from a quarter of an hour on.
- **A place for the camera is out** when it is in the ground, a building, a tree or the sea, when something drives through it, or when a building or a wall of smoke hides what the shot is about. Of the others the one wins that has the subject in a good size, much going on, and light from the side. Two shots in a row are not of the same kind, and a unit that had its own shot in a scene is worth much less there afterwards. A subject that is cut at the edge of the picture is worth less. Soldiers are never nearer than 25 m: their models are not made for it.
- **The way of a unit is smoothed** before the camera goes along with it, so it does not shake with each turn.
- **The last chord is fixed, the beginning is not.** The music sets in at one of a few places, so that its real end meets the last blow. The bars of the three pieces were measured with `tools/sounds/beats.py`. A new piece of battle music needs a line in `Piece.All`.
- **The clock follows the music.** The match runs a little faster or slower until it is where the shot wants it. When the computer stops for a moment the match catches up.
- **By day the sun is low and warm,** there is haze, and the sky has clouds. At dusk the sky glows and the sea mirrors it. Night, rain and snow stay as they were.
- **A match that can still be continued** (saved and not finished) shows only what the own team saw, as its replay does.
- **Everything has the same picture on every screen:** 2.39 to 1, between black bars. The far background is soft from quality High on.
- **There is no "save as a file".** Writing a film needs a program for each system, and Godot can only do it when it is started in its own way. A film that breaks off or stutters would be worse than none. The computer's own recording of the screen (Cmd, Shift, 5) works.

## The film behind the first screen

`game/HomeFilm.cs` shows `game/assets/film/home.webp` behind the menu, and over it plays `home.ogv` when it is there: 42 seconds without a beginning or an end, 3200 x 1800. The still picture has 3840 x 2160. All six parts are in the evening. The film shows them in the order 2, 1, 5, 4, 6, 3, and begins with the still picture, out of the middle of part 2:

1. A red fortress in the river (Great Delta).
2. A giant with a searchlight before a castle (Storm Coast).
3. A village in the evening sun, with people, smoke and the sun on the water (Coral Isles).
4. A grey keep by the sea (Storm Coast).
5. Warships in line cross the path of the sun (Storm Coast).
6. A desert fort in the water (Salt Coast).

Where words can stand without a curtain behind them. The sky is quiet in every shot, everything below it is 3 to 10 times as busy:

| Shot | Quiet | Busy |
|---|---|---|
| 1 red fortress | upper fifth; lower right quarter (dark sea) | left half below the sky |
| 2 giant | left half down to three quarters | right half, all of it |
| 3 village | upper tenth | everything else, most of all the path of the sun in the middle |
| 4 grey keep | upper sixth | everything else, evenly |
| 5 warships | upper two fifths, the full width | the middle, where the ships are; the sea below is even and dark |
| 6 desert fort | upper tenth; lower left (even, dark sea) | right half below the middle |

So: only the upper tenth is quiet in all six, and it is bright (light 130 to 150 of 255, in the giant 90 to 100). Words at the left, a key at the lower right and keys at the foot need a dark ground of their own.

- **It is a video and not a battle,** so it costs no loading time. A live scene would show new models by itself, but it needs 5 to 10 seconds to load and the full graphics card all the time, only for a menu.
- **Drawn with 3840 x 2160 points, kept with 3200 x 1800, 24 pictures a second.** The film may have 90 MB, and at that size the smaller one looks a little better in all parts (SSIM 0.940 against 0.937): Theora, the only film Godot plays, needs its bytes for the walls and the sea. The same quality for every picture (`-q:v`) is better than the same number of bytes; it is 5.25 now, which makes 87 MB. GitHub takes no file over 100. The player of Godot makes its pictures on the main thread and cannot do it beside. Measured without a graphics card in the cloud, for one picture: 5 ms with 1080 lines, 10 with 1440, 15 with 1620, about 17 with 1800, 25 with 2160. A Mac with an M1 Pro should need about half; nobody has measured that yet. The game writes what it measured into its log.
- **It runs at every preset, Low too:** a preset is about the battle. Where the computer needs more than 26 ms for a picture (the middle of 36) the film goes away and the still picture stays, until the next start.
- **Without the film the still picture drifts slowly.** The old film of 720 lines is gone: over the sharp picture it looked like a step back.
- **It begins again only every 2 seconds,** where the film has a picture that needs no other one, so coming back to the menu does not wait.
- **Places before units.** At this size one sees that a unit is made for a player high above. The walls are painted by a program, so they can be painted finer: `tools/film_copy.sh` makes a copy of the game with four times as many points along each side for fortresses, and the film is drawn with it. Nothing of that is in the download.
- **What only the film has** is in `tools/film_look.patch`, which only that copy gets, so a match never pays for it: small waves, no reflection of the plain ground below the horizon, finer spray, a surface on pebbles. Shadows reach the horizon. When the shaders change and the patch no longer fits, `tools/film_copy.sh` stops.
- **One command for each part:** `tools/home_film.sh FOLDER PART`, then `join`. It can be stopped and goes on, and several computers can share the work: smoke falls the same everywhere (`SameLuck`) every picture waits for its tick (`Battle.WaitsForTicks`), and wind and waves begin at the same moment. A picture takes about 50 seconds without a graphics card, all of them 16 hours. `LOOK=1` draws one picture of a part: look at it in full size first. `TEST=1` draws all of the part in small and looks for things that vanish or flash (`tools/film_check.py`): that too comes before the long drawing, and once more over the finished film.
- **Discs of light:** something thinner than a point can give a broken number, and the glow makes a disc of it for one picture. `tools/film_mend.py` finds them and fills the place from the pictures beside it. `join` does it by itself; it found 13 in 1152 pictures.
- **When it looks for flashes** `tools/film_check.py` also names the beginning and the end of the fades between the parts (pictures 72 to 96, and every 168 after that). Those are none.
- **Four parts are places, so they stay the same.** The giant and the warships are moments of matches, given by a seed. When rules, prices or computers change, the same seed is another match, and a saved tape does not help either: it only holds the orders. Then new moments are needed. `dotnet run -c Release --project src/SpeedTest -- film 1v1 Admiral from=5009 map="Storm Coast" minutes=26 hour=Dusk sights` lists villages, giants that walk, ships that fire together or sail in peace, and soldiers on ropes, each with its tick and place.

## Making pictures of it

    tools/film.sh REPLAY FOLDER [--plan] [--each=2] [--only=3,4]

The last fight of a giant, three pictures of each shot:

![A giant is shot at, staggers, and falls into the sea](../design/shots/35-film-giant.jpg)

It saves one picture of each shot and puts them on one sheet. `--plan` only says which scenes and shots there would be. A tape for it comes from `dotnet run -c Release --project src/SpeedTest -- film 1v1 Hard from=5 map="Storm Coast" minutes=40 out=FILE`: see the first lines of `src/SpeedTest/FilmCheck.cs`.

`PARTS=film tools/selftest.sh` plays a match, goes to every shot of its film and looks where the camera is, whether the subject is in the picture and whether the match is at the right moment. It also ends films with keys and a click.
