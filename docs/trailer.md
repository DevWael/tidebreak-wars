# The trailer

A video of 79 seconds, one of 30, and a still picture, for people who have never seen the game. Everything in them is the game: real matches of the computer, its own light, weather, sounds and music. Only the camera is free.

The videos are not in git. `tools/trailer.sh FOLDER` makes them again.

![The long one, two pictures of each shot](../design/shots/trailer-sheet.jpg)

## The story: the sea decides

One tide, from one dawn to the next.

| Time | What one sees | What one hears | What one feels |
| --- | --- | --- | --- |
| 1. 0 to 8 | A wide bay in the first light. The sea goes away, minutes in seconds, and the ground comes out | The surf goes farther and farther off, gulls, wind | Something is wrong |
| 2. 8 to 11 | A sailing ship stands on dry ground | A hull that groans. Then nothing at all | Silence |
| 3. 11 to 13 | *The sea leaves* | Nothing | |
| 4. 13 to 25 | An army walks over the bottom of the sea. Tanks. The lines meet | Drums. One shot for each bar, then two | It gets larger with every shot |
| 5. 25 to 34 | Aircraft. Two giants fight, and one loses its head | The drums break off with it | Too large already |
| 6. 34 to 41 | Evening. A last vehicle leaves. The ground turns into water. *It comes back* | The siren, alone, and the water | Fear |
| 7. 41 to 58 | Night on the flood: fleets where the army stood, a whirlwind, a ghost ship, a volcano, a mountain that falls into the sea | The whole orchestra | More than one can take in |
| 8. 58 to 71 | Dawn. A giant in the sun. Two of them hold each other in the high water. One falls into the sea | The last chord is the blow | The end of something |
| 9. 71 to 74 | The sea is high and flat. A drowned tank, the sun | Only the sea, as at the beginning | Calm again |
| 10. 74 to 79 | *Tidebreak Wars* | One wave | |

## How it is made

| Step | What it does |
| --- | --- |
| `tapes` | The computer plays six matches (`trailer` of `src/SpeedTest`), keeps each as a replay with a state every minute, and lists the moments that are worth a picture |
| `draw` | The game shows such a replay and draws the shots of [shots.txt](../tools/trailer/shots.txt) picture by picture (`game/Trailer.cs`) |
| `ears` | The same shots again without pictures: the engine writes down what is heard in them. Music and speech are off |
| `cut` | `tools/trailer/cut.py` joins them after [long.txt](../tools/trailer/long.txt) and [short.txt](../tools/trailer/short.txt), with the music, the words and the name |

- **A new shot** needs a moment and two places of the camera, see the top of `game/Trailer.cs`. `ONLY=name EVERY=20` shows it in a minute.
- **The replays belong to the rules of 0dcdf2d5.** With other rules a replay does not open, and the same seed is another match. For exactly this film check out d96b4338 of the branch `trailer`. For a new one look for the moments again.
- **Time:** the full size takes about six hours without a graphics card, and 6 GB of memory for a large map. With one it takes minutes.

## Decided

- **No feature list, no voice, two short lines and the name.** The tide explains itself.
- **The cuts are on the bars.** The music is "Volatile Reaction", the battle music of the game. A bar has 2.71 s, and the giant hits the water on the last chord.
- **The picture is 2.39 to 1**, with 24 pictures a second.
- **No country's flag behind the name.** The end belongs to the sea.
- **The credit stands under the name.** The music is by Kevin MacLeod, CC BY 4.0: it may go out only with this line. The trailer was cut when a few sounds still came from the Sonniss bundles, which allow this in a finished film; today all other sounds are made for the game, see [sources.md](sources.md) and `game/sounds/credits.txt`.

## What a fresh reader said

Someone who did not know the game judged the first cut from a sheet with times. The tide was clear without any text. What was weak, and what changed:

| Weak | Now |
| --- | --- |
| A submarine on the ground says little | A sailing ship with its sails up |
| Barges on the largest hit of the music | A sea battle at night |
| The ghost ship was hard to see | Nearer, from the side |
| Every cut had the same length | Half bars between the whole ones |
| The disasters came from nowhere | They follow the light: day, night, dawn |
| The last fight was one still camera | Three shots, nearer each time |

## Not proven

- Nobody has listened to it: the mix was made with numbers and curves only.
- There is no shot from below the water yet.
