# The download

What a package of the game weighs, what was made smaller, how it was proven, and how to keep it so. MB are 1,000,000 bytes; Finder and GitHub count a little differently (1052 MB are 1003 MiB).

## The result

| MB | Before (0.19) | Now (0.21) | |
| --- | ---: | ---: | ---: |
| **Mac** | 1,052 | 693 | -34 % |
| **Windows** | 979 | 638 | -35 % |
| **Linux** | 972 | 632 | -35 % |

What is in the Mac package, each file packed alone, so the sum is a little more than the package. Versions 0.20 and 0.21 also brought new things, so what was won is a little more than this table says.

| MB | Before | Now |
| --- | ---: | ---: |
| Pictures of units | 204 | 126 |
| Pictures of buildings | 110 | 76 |
| Pictures of scenery | 85 | 66 |
| Pictures of the menus | 66 | 13 |
| Portraits | 31 | 12 |
| Ground, armoury, commanders and other pictures | 33 | 30 |
| Speech, six languages | 143 | 102 |
| Music, loops and long sounds | 39 | 41 |
| Short sounds | 50 | 19 |
| .NET, for two processors | 68 | 35 |
| Maps | 64 | 41 |
| Engine | 59 | 59 |
| Models and plants | 52 | 33 |
| Code of the game, twice, with the maps for the rules | 35 | 28 |
| Film behind the first screen | 14 | 14 |
| Fonts, tables, movement of soldiers, icon, rest | 15 | 13 |

49 short sounds are counted with the long ones now, because they are `.ogg` files.

Half was the aim. More was to be had only with changes that one can see or that a measure can hear, so it stops here.

| Part | How | Page |
| --- | --- | --- |
| Pictures of the menus and portraits | They go along as they lie in git | [below](#pictures-as-they-are-in-git) |
| Pictures of the models | Written so that a .zip packs them better | [below](#pictures-of-the-models) |
| Speech and short sounds | Packed as far as a measure of the ear allows | [download-sound.md](download-sound.md) |
| Maps, .NET, models, fonts | The same numbers, packed better; what nobody asks for stays out | [download-parts.md](download-parts.md) |

## The ten largest things (0.27)

Mac for Apple processors, 750 MB. Intel has 754, Windows 758, Linux 752. Since 0.21 the film of the first screen brought 72 MB, the Arabic speech 14, new scenery 21. Only the last two columns are about what could be done, and none of it was done.

| | What | MB | It would save | What it costs |
| --- | --- | ---: | --- | --- |
| 1 | Pictures of the units | 128 | about 60 with half the points for the detail of all | One sees it from near. Tried and left out |
| 2 | **Film of the first screen** | 86 | **about 26 with 2560 x 1440, about 48 with 1920 x 1080** | Less sharp on a large screen. Worked out from four of its 42 seconds |
| 3 | Pictures of the scenery | 84 | as 1 | as 1 |
| 4 | Pictures of the buildings | 76 | as 1 | as 1 |
| 5 | Speech in Spanish, Portuguese, Turkish, Chinese | 66 | 66 as a download of its own | The player has to fetch his language |
| 6 | Maps | 43 | nothing without loss | |
| 7 | Models and plants | 36 | nothing without loss | |
| 8 | Music and Arabic speech | 32 each | 3 for the music | Bars that have to join |
| 9 | Engine | 28 | an engine built without what the game does not need, not tried | A build of our own for each system |
| 10 | Short sounds, .NET, code of the game | 19, 17, 16 | little | |

**The film is the first thing to ask about.** It is one file, it is only seen in the menu, and `QUALITY` in `tools/home_film.sh` or a smaller `scale` makes it again.

### Two packages for the Mac

One for each kind of processor: `TidebreakWars-VERSION-mac-apple.zip` (M1 and newer) and `-mac-intel.zip`. Both processors in one, as until 0.26, would be about 815 MB: the engine, .NET and the code would be in it twice, 60 to 65 MB.

**The trap.** For Apple processors alone Godot takes the pictures in another form (ASTC). The first try had 907 MB, because `src/Pictures` packs only BPTC. Every Mac had BPTC until now, so `game/addons/tight` puts that form into this package too. All 1158 pictures were loaded out of the finished package, all in that form. A real Mac has not started it yet.

## Loading and memory

The finished Linux packages, without a window, Salt Coast chosen at the moment of START, three times each in turn, the middle one:

| | 0.19 | Now |
| --- | ---: | ---: |
| The match stands | 5.9 s | 5.2 s |
| Memory of the program afterwards | 1,477 MB | 1,431 MB |
| Most memory while it loads | 2,135 MB | 2,404 MB |

The most is higher because the heights and the materials of a map are unpacked at the same time now. The memory of the graphics card was not measured; the pictures have the same form and size there as before.

## When a build grows

`tools/release.sh` ends with `tools/download.py check`. It compares each package with `docs/download.json`. More than 5 % larger is a FAIL, and it says which parts and which files are to blame. The build is there all the same: a person decides.

| To do | Command |
| --- | --- |
| See what is in a package | `tools/download.py table PACKAGE --files=20` |
| Compare a build with the last known one | `tools/download.py check build/release-VERSION` |
| The growth is wanted: take the new sizes as known | `tools/download.py keep build/release-VERSION`, and commit `docs/download.json` |

After new maps run `tools/maps/tight.sh`, after new speech `tools/sounds/smaller.py`. Pictures need nothing: the release does them.

## Pictures as they are in git

Godot stores a picture for the screen again without any loss, also when it lies in git as WebP with loss. That makes it four times as large and not better. Now the file of git goes into the package. The engine itself says that all 252 pictures of the menus and portraits treated so have the same points as before. They also load quicker: 9.1 ms each in the menus, 12.4 before.

Pictures with see-through places are left alone: Godot has its own way with these.

## Pictures of the models

They have the form that the graphics card reads by itself (BPTC, 16 bytes for 4 x 4 points). This form stays, so the memory of the graphics card and the time to load are the same. Only which bytes stand there is new. A .zip finds what stood in the last 32 KB. So `src/Pictures` goes through each picture, and where an earlier block says nearly the same, it is taken over: all of it, its two colours, or where the points lie between the colours. Each change has a price, and is made only when it saves enough for it.

**What may cost how much** stands in `How` in `src/Pictures/Program.cs`. It was found by looking at the worst places enlarged:

- Smooth places pay less than rough ones, shiny ones less than dull ones: there one sees a fault first.
- A change of a normal counts three times as much as one of the roughness.
- Buildings pay half, scenery a third, pictures of 512 points a third and of 256 a tenth: they have few points for a metre, so each stands large on the screen. Without this a window frame of a small house had teeth, and planks had square stains.
- Ground, foam and portraits pay little. The four pictures in layers (ground, waves) are not touched.

**Godot does not undo it.** The program tells Godot the new sum of the file, and keeps its own list in `game/.godot/pictures.json`. A picture that is done is not done again, also when a run was broken off, and only one run at a time works in a folder. The first time takes 6 minutes on four processors of the cloud, after that a second. On a Mac it was not measured. After a change of a price it throws the pictures away and Godot imports them once more; `tools/release.sh` does that by itself.

**The proof.** `tools/pictures/near.sh` shows each model from 3.2 m, as near as the wheel goes in the photo mode: three places of it and all of it, before and now, with the light and the paint of the game. The numbers are for 1280 pictures of 320 models:

| | Off by, of 255, on average | The worst picture | Alike (SSIM), on average | The worst picture |
| --- | ---: | ---: | ---: | ---: |
| Units | 0.30 | 1.87 | 0.9988 | 0.9913 |
| Buildings | 0.34 | 1.34 | 0.9989 | 0.9952 |
| Scenery | 0.31 | 1.39 | 0.9991 | 0.9965 |

The armoury comes nearer to a small unit, to about 1.6 m. Six of the most difficult ones were looked at from there: alike 0.9928 or more, no worse than from 3.2 m.

![The worst places, before and now](../design/shots/download/pictures-near.jpg)

The light is a copy of what the game does and not the game itself, and there was no graphics card, only a program that draws like one.

**Tried and left out**

- **Places that no triangle touches** are a third of each picture. They cost nearly nothing already, because they are smooth.
- **A stronger packer for the .zip** (libdeflate, zopfli) brings 2 %.
- **Half the size** for some pictures: from near no model has more points than one sees.
- **Making the pictures ready on the computer of the player** would save much more. The first match would wait for it, and everything would lie on the disk twice.

## Left for the owner

What nobody uses is gone since 0.27: [tidy.md](tidy.md).

**In the package**

| What | MB in a package | Why it is a question |
| --- | ---: | --- |
| Speech in five other languages | 98 | It could come as an own download. Then a player has to fetch it |

**In the repository** (956 MB in `.git`; the history is not touched)

| What | MB | |
| --- | ---: | --- |
| Files of today | 548 | |
| Older versions of files, only in the history | 359 | Units 108, sounds 76, buildings 55, pictures in `design/shots` 31, armoury 19 |
| New with this work: speech packed anew | about 100 | Once. The files from before stay in the history |

**To listen to:** nobody has heard the new speech and the short sounds. [Which files are the worst](download-sound.md#what-an-ear-should-check).

**To try:** the Mac and the Windows package were made in the cloud and only looked at from outside. Start each once before it is published.
