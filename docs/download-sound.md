# The sounds in the download

After the pictures, the sounds were the largest part of the download. They take a third less now. This page says what was done, how it was judged, and what is still open.

**Nobody has listened to it.** All below is measured. The numbers say that the noise which was added lies under what the ear can find beside the voice. A measure can be wrong, so please listen to the files at the end of this page.

## What it takes

In MB of a million bytes. "In the zip" is all files of a group behind each other, packed as `zip` does it; that is nearer to the real download than packing each file alone.

| | Files | In the game before | now | Each file packed alone, before | now | In the zip before | now |
|---|---|---|---|---|---|---|---|
| Speech, six languages | 5,343 | 152.9 | 110.8 | 143.1 | 101.4 | 133.3 | 90.0 |
| Short sounds | 322 | 63.7 | 25.1 | 49.8 | 20.3 | 50.0 | 20.3 |
| Music | 14 | 32.3 | 32.3 | 31.7 | 31.7 | 31.7 | 31.7 |
| Loops and long sounds | 44 | 7.8 | 7.8 | 7.6 | 7.6 | 7.6 | 7.6 |
| **All** | 5,723 | **256.7** | **176.0** | **232.3** | **161.0** | **222.5** | **149.5** |

Half was the aim, and it is not reached. More was possible only with files that are outside of the limits below.

## What was done

**Speech** is Vorbis as before, mono with 44.1 kHz, but with less data. There are no originals, so it is packed for the second time. Each file has the lowest quality that keeps all limits: quality 4 for 3,269 files, 5 for 1,751, 6 for 296 and 7 for 14. 13 files keep none of them or would not get smaller, and stay as they were. Below 4 hardly anything can be won: quality 2 would save a twelfth more and is clearly worse in the measure.

**Short sounds** have three ways, and each file has the first that keeps the limits:

- **QOA,** 171 files. Godot packs the `.wav` when it imports it (`compress/mode=2` in the `.import` file). The `.wav` in the repository is not touched.
- **Vorbis,** 49 files, as `.ogg` in place of the `.wav`: bells, horns, alerts, lifts and the like, which are heard now and then. It takes 0.4 ms to begin, so shots and hits never get it.
- **Plain,** 102 files, mostly shots: QOA put a noise into their quiet, high part.

**How long a sound is heard** was read from the plain samples (`Mixer.HeardFor`), and a packed file cannot be read. `game/sounds/heard.json` has the numbers of the plain files. Without it the battle of the sound test played 847 sounds and not 1,195, because each kept its place too long.

**A file is never packed twice.** What this tool has made has the tag `smaller=q4` (or another number) inside. A second run changed no `.ogg` at all. The 13 that stayed are tried again each time, always from the same file.

## How it was judged

`tools/sounds/smaller.py` compares each file with the one from before. It works out how much noise the louder parts of a sound hide in each of 109 bands (the model of the ear of ITU-R BS.1387), and compares what was added with that. 0 dB would be just at the edge.

| Limit | Why | Speech: middle, worst | Short sounds, packed: middle, worst |
|---|---|---|---|
| Noise at least 10 dB under the edge | The best of the old file is kept, with a margin for a model that is not exact | -11.0, -10.0 | -14.6, -8.8 |
| From 2 to 8 kHz at least 8.5 dB | There the ear is sharpest, and speech has its consonants | -9.7, -8.5 | -19.0, -7.5 |
| At most 10 % of the moments with any band over the edge | A mean can hide a short fault | 4, 10 | 1.5, 25 |
| No 12 ms more than 3 dB over it (99 of 100) | Vorbis can put noise before a hard sound | -5, 2.9 | -10.3, 2.0 |
| Loudness within 0.1 LU | | -0.02, 0.10 | 0.00, 0.10 |
| The same length to the sample, no clipping | | all | all |

The limits are where good first packing lies: 60 of our plain sounds, packed once with Vorbis 4 and 5, have -11.6 and -12.7 dB in the middle and -10.0 and -11.2 for the worst twentieth. Vorbis 5 is widely held to be good enough that people do not find it. That was not tested here.

**Shots with the sea.** A shot may be past a limit alone (down to -8 dB, and up to 25 % of the moments) when it keeps all of them with the quietest second of the sea under it. The sea always sounds in a match. Who has turned it off hears the shot without it.

**A second opinion.** ViSQOL, another measure, from 1 to 5, gives the 39 worst files of the speech 4.62 in the mean and 4.37 at least. It gives 4.73 when a file is compared with itself.

![Spectra of the worst speech](../design/shots/download/sound-speech.jpg)
![Spectra of the worst short sounds](../design/shots/download/sound-short.jpg)
![How the files are spread](../design/shots/download/sound-spread.jpg)

## Time

Measured beside other work on the same computer, so the times are rough.

| | Plain | QOA | Vorbis |
|---|---|---|---|
| To begin a sound | under 0.001 ms | 0.05 ms | 0.4 ms |
| To mix 11.6 ms of it | 0.003 ms | 0.008 ms | 0.017 ms |

32 QOA sounds at once take about 1.5 % of one processor more than 32 plain ones. Loading all 322 took 118 to 139 ms before and 62 to 141 ms now. In the sound test the sounds take 0.03 to 0.07 ms in a picture before, and 0.05 to 0.08 now. The limit is 0.1. The counts of the battle are the same as before within what two runs differ.

## What was left alone

- **The music.** With quality 5 it would take 23 MB and not 31, but 6 of the 14 files are then outside of the limits. With 6 all are inside, and it saves only 3 MB. That is not worth a second packing of files whose bars have to join.
- **The loops and long sounds,** for the same reason, and because a loop has to fit to the sample.
- **Fewer kHz for speech.** It gave as much noise for the same size.
- **A code table of its own for each file** (OptiVorbis) changes no sample and makes each file smaller alone. In the zip it is worse: the tables of all files with one quality are equal now, and the zip keeps one for many.

## Sounds that nothing plays

Nothing was deleted, and nothing is kept out of the package.

| File | `.wav` | In the game now | Why |
|---|---|---|---|
| `surge` | 988 KB | 200 KB | It has a row and a player, and no line of the code asks for it. [sound.md](sound.md) says so too |
| `drown0` to `drown2` | 671 KB | 137 KB | It has a row, and no line asks for it. Units make no sound when they are lost |

`fall` is said to be unused in `SoundTable.cs`, but the houses play it. All speech has a line that plays it: the 53 lines that the narrator no longer says have no files any more. All other files belong to a row, a loop, a weapon, the music or a picture of the code that names them.

## What an ear should check

With headphones, the file from before and the one of now:

1. Speech: `es/a_russia_enemy_ready0`, `tr/a_russia_ice_risk0`, `tr/v_infantry_move3`, `pt/v_redboat_retreat2`, `ar/v_redtank_retreat1`. Is an S or a T softer, or does something hiss with the voice?
2. A whisper, and a commander in the language window: is the silence between the words still silent?
3. Short sounds: `shot_magnet0`, `torpedo0`, `shot_sharp-feathers0`. Is there a hiss at the end that was not there?
4. A battle with the sea turned off in the settings.

Files from before: `git show 9fff6208:game/sounds/NAME > before.ogg`.

## To do it again

```
python3 tools/sounds/smaller.py                                      # new files only
$GODOT --headless --path game --import
python3 tools/sounds/smaller.py --check BEFORE --rows=rows.csv       # BEFORE: a copy of game/sounds from before
python3 tools/sounds/smaller.py --pictures BEFORE design/shots/download --rows=rows.csv
$GODOT --headless --path game -- --soundtest --before=BEFORE         # reads the plain files as the game always did
```

The files from before stay in the history of the repository, and the new ones come to it: about 100 MB once.
