# The sound of a battle

For builders and for whoever makes sounds. `game/SoundTable.cs` lists everything that can be heard, `game/Sounds.cs` plays it, `game/Mixer.cs` decides what gives way.

## Adding or replacing files

Put the files into `game/sounds` and start `godot --headless --path game --import` once. Nothing has to be changed in the code.

- **Names.** A sound called `hit` looks for `hit.wav` or `hit.ogg`, and for `hit0`, `hit1` ... `hit31`. It uses as many as there are, never the same twice in a row on the map. The numbers may have holes.
- **Which names there are:** the rows of `SoundTable.cs`. Each says the name, what it matters, the least gap between two at one place, the loudness, what is played when the file is missing, and what is heard from more than 240 m away.
- **A sound for one weapon only** needs no row. If such a file is there it is used, else the usual one:

| File | For | Example |
|---|---|---|
| `shot_ID`, `impact_ID` | a weapon of `data/game/weapons.csv` | `shot_hypersonic-missile0.wav` |
| `launch_ID`, `strike_ID` | a big weapon of `data/game/powers.csv` | `launch_tsar-bomb0.ogg` |

- **To make them small** run `python3 tools/sounds/smaller.py` once after new files, then import again: [download-sound.md](download-sound.md). A packed short sound has its length in `heard.json`. When you replace a packed `.wav`, delete its `.import` file and import once before you run it, so that the new one is judged anew.
- **A missing file** never stops the game: the next best sound is played, or none, and a warning is written.
- **Loops** are .ogg: `surf wind rush gulls tanks hovers ships`, and `bomber sandstorm rain sunbeam`, which move with a strike.  `mountain` is the roll of a land that works ([wild.md](wild.md)); `eruption` is the blow when it opens, `foghorn` and `aground` belong to the ghost ship. All are made by `tools/sounds/wild.py`.
- **The alarm** should rise within 6.5 s, stay even until 2.5 s before its end, and be longer than 10 s. The game lets it go on until the hit. A shorter file is repeated as a whole.
- **Loudness:** all files are equally loud (`tools/sounds/level.py`), and `Level` in the table alone decides what stands out.
- Speech is in `Voices.cs`: see [narrator.md](narrator.md). Music is in `Music.cs`, that of a match in `BattleMusic.cs`: see [battle-music.md](battle-music.md). They have fixed names.
- **While the match is paused,** with Esc or with P, the music, the sea and the wind are silent: the player may want to think of something else. The music goes on where it stopped. When a slider for it is moved in the settings, it plays for three seconds.

**The big arsenal** has its sounds from `python3 tools/sounds/arsenal.py FOLDER`: lightning, beams, flames, cold, harpoons, the mortar, fireworks and domes, all made out of nothing. Level them with `tools/sounds/level.py --write FOLDER` and copy them into `game/sounds`.

**The warriors** have theirs from `python3 tools/sounds/warriors.py FOLDER`, in the same way: their weapons, and what they do besides shooting. `drums` is one bar of exactly 2 s without a gap at its end, made to be repeated.

**The vehicles** have theirs from `python3 tools/sounds/vehicles.py FOLDER`: a shot of its own for each, and what they do besides shooting (`charge magnet magnet_off mirror raise ambush`). `charge` rises for as long as the shot charges, so that whoever hears it knows how much time is left.

**The ships** have theirs from `python3 tools/sounds/ships.py FOLDER`, in the same way: their weapons, the blow of a charge under water, the star shell, a ship that breaks, a boat that is let down, and a hull that sits down on the flats.
**The gulls** are from `python3 tools/sounds/gulls.py FOLDER` and **the launch of a great weapon** from `python3 tools/sounds/launches.py FOLDER [NAME]`: how, and how sure we are, is in [own-sounds.md](next/own-sounds.md).
**The horns of the ships** after a victory, and those of the vehicles where the sea is out, are from `python3 tools/sounds/horns.py`: two pipes that are not quite in tune, and their echo from the coast. No recording is used.
**The aircraft** have theirs from `python3 tools/sounds/flyers.py FOLDER`: guns, lightning, the cold bomb, and the hook that lifts a vehicle.

## What gives way

Not more than 32 sounds of the map play at once. Speech, music, the sea, the tide siren, the alarm, and the sounds without a place have players of their own. The weights, from the top: **Warning** (alerts), **Own** (answers to you), **Big** (big weapons), **Near** (shots and explosions in the picture), **Far** (the same outside of the picture or more than 240 m away), **Small** (bullets on armour, misses, welding, sonar).

- **A sound never cuts off one that stands above it.** When there is no room, first a sound goes of which only the quiet end is left (20 dB below its loudest moment, about half of most files), then the one that matters least. One that matters as much stays, unless the new one is 18 dB louder. If nothing may go, the new sound is not played.
- **Many equal ones become one.** Equal sounds at one place in the same picture, or within their gap, are one sound that is up to 6 dB louder. When three quarters of the room is taken, equal ones within a quarter of a second and a wider circle become one too. Not more than four equal sounds play at one place.
- **What goes fades** in 0.06 s, so it does not click.
- The gap of a sound has to be shorter than the time between two shots. The sound test looks at every weapon.

A volley is heard shot by shot when it leaves, as it is where it lands.

**A unit that is lost makes no sound of its own,** since December 27, 2026: the owner found them too many. The shot that hits it is heard, the picture shows it, and the narrator tells of losses now and then. Buildings and bridges still go with a bang.

**A blow is the loudest thing.** The hits of big weapons and the fall of giants and main buildings go through the channel `Blows`. It follows the loudness of the effects but not their compressor, and all other channels make room for it. In the breath before it the effects are quieter (`Sounds.Hush`). Numbers: [great-moments.md](great-moments.md).

**What the voice says makes no sound of its own,** since the same day: one event, one channel ([wording.md](wording.md)). `Battle.Hear(line, sound)` plays the sound only when the announcer does not say it. `Play` and `PlayAt` take a `rest`: for so many seconds after itself a sound is not played again. The beep for an attack outside of the picture has 20 s, a promotion 10 s, new units 5 s.

## Weather

What is there: `rain` and `sandstorm`, the loops of the strikes, run in the background with the strength of the weather; `wind` gets louder in every storm, most in snow; `thunder0` to `2` play softly and deeper from the channel of the sea, one to three seconds after a flash. The gulls are silent. In fog the wind goes down.

Missing, for the sound agent. All are quiet beds of 30 to 60 seconds without anything that stands out, as .ogg loops:

| File | What | Until then |
| --- | --- | --- |
| `snowstorm` | Wind with hiss and a low howl, no whistling | `wind`, louder |
| `fog` | Muffled air, a far foghorn at most once in the loop | silence |
| `rain_far` | Steady rain from above, softer and wider than `rain`, which was made for a storm cloud nearby | `rain` |
| `thunder_far0` to `2` | Rolling far away, 4 to 6 seconds, no crack | `thunder`, slower |
| `storm_comes` | One gust that swells for 4 seconds, when the front reaches the view | nothing |

## The thread that mixes

Godot mixes on a thread of its own. Each time a volume is set, it makes a new list of volumes for that thread and throws the old one away about two pictures later, also when the thread still reads it. On a computer with far too much to do and very short pictures the program can end there; that was seen twice in many hundred runs: at the start of a part of the self-test beside the rules tests, and on January 2, 2027, in the part `evening`, with two games in one program beside two other programs. So what follows something in every picture (music, the coast, alarms, commanders) tells only what is new: `Follow` in `game/Volumes.cs`. The music alone told two volumes in every picture and tells none now while nothing changes. Sounds in the world are told by the engine itself, so it is rarer now and not impossible.

## Measuring without ears

`$GODOT --headless --path game -- --soundtest [--soundfile=/tmp/battle.wav]` takes about a minute. It plays a battle of 300 units with nearly every weapon and two strikes in real time and listens to what leaves the game: counts by weight, loudness, peaks, time. Then it checks the rules above one by one. `tools/test_all.sh` runs it.

The same battle before and after the change of December 2026:

| | Before | After |
|---|---|---|
| Asked for | 2288 | 2950 |
| Played | 1260 | 1116 |
| Became part of an equal one | 0 | 1079 |
| Not played | 1028 | 755 |
| Cut off while still loud | 664 (53%) | 257 (23%) |
| ... of these by one that matters less | 154 | 0 |
| Big weapons cut off | 8 of 11 | 0 of 72 |
| Loudness, highest peak | -15.4 LUFS, -3.7 dB | -15.5 LUFS, -3.2 dB |
| Time in a picture | 0.036 ms | 0.035 to 0.046 ms |

More is asked for now, because each shot of a volley and the warnings are counted; the hits of the rocket rain counted as near explosions before. Before, every sound that came too soon after an equal one anywhere on the map was thrown away; that is "not played" in the first column. Two runs differ by a few percent, since they are played in real time.

## For the ear of the owner

Two minutes and a quarter of the new music of the battle, `mix.ogg`, with the sea under it. All else is measured; these five things only an ear can decide:

| In the mix | Question |
| --- | --- |
| 0:16 | A big weapon starts: a deep **blow**, and a long **low tone** after it. Large, or made? |
| 0:49 | The music sinks, and there is **only the sea**. Too long, or right? |
| 1:33 | Something comes: **only the low end** of the piece. Is it a threat, or a bad loudspeaker? |
| 1:55 | The fight begins and everything opens. Does it **give you goose bumps**? |
| 1:55 to the end | The **big drums** under the guitars. Do they push, or are they in the way? |
