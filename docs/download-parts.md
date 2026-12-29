# Smaller parts of the download: maps, .NET, models

December 29, 2026. What was made smaller in a package of the game besides pictures and sounds. Nothing was lost on the way: every height, every colour, every corner of a model is the same number as before. `tools/download.py table PACKAGE` says what is in a package.

## What it brought

MB as they are packed in the .zip:

| What | Before | Now | How |
| --- | ---: | ---: | --- |
| Maps for the eye, `game/maps` | 63.9 | 40.5 | [A better guess](#maps) |
| Code of the game, for each processor. The maps for the rules are in it: 9.6 before, 5.9 now | 17.6 | 13.7 | The same |
| .NET, for each processor | 35.8 | 19.2 | [Files that nobody asks for stay out](#net) |
| Models, with plants and the small ones of the armoury | 51.5 | 32.6 | [Nothing twice, and one block instead of thousands](#models) |
| Fonts | 3.3 | 2.6 | One block |
| **The whole .zip:** Mac | 1,051.5 | 968.6 | |
| Windows | 978.9 | 914.4 | |
| Linux | 971.7 | 908.5 | |

The numbers for .NET are those of Linux. The Mac has .NET and the code twice, once for each processor.

## Maps

A map is a picture of numbers: heights, shares of the materials, kinds of ground. gzip only finds what comes again exactly, and in a landscape nothing does. `src/Rules/Tight.cs` guesses each number from the five beside and above it, and writes how wrong the guess was. What is usual there takes few bits. Heights and shares need a little more than half of what gzip needs.

- **Not Brotli.** It was tried on the best order of the numbers: 2.0 MB for the heights of Salt Coast. The own form takes 1.7, and gzip took 3.3.
- **The game reads both forms.** The scripts in `tools/maps` and `tools/coast` still write gzip, because Python has nothing better built in. **Then run `tools/maps/tight.sh`.** It needs only the .NET SDK. It reads every array again and compares it before it writes a file. `tools/check.py` says when it was forgotten.
- **Colours stay as they are**: they are WebP pictures already. So do the pictures of the map cards.
- The practice maps for tests stay in the old form: they are drawn from plain numbers, and gzip does that better.
- A block has a sum of all its bytes. A damaged file is noticed before anything is made of it.

**What depends on the files:** nothing that is kept. A save and a replay belong to the build of the rules, as always. Two players of the network game compare a print of code and data, in which the bytes of the maps are: both have the same version, so both have the same files. The rules get the same numbers as before, so a match is the same.

| To do | Command |
| --- | --- |
| Pack new files | `tools/maps/tight.sh` |
| Compare with older files, in either form | `tools/maps/tight.sh same FOLDER` |
| Measure the reading | `tools/maps/tight.sh time` |
| Get a file in the old form, for a script | `tools/maps/tight.sh plain FILE FOLDER` |

**How it was proven:** every array of all 30 files was compared twice, by the tool, and by a script in Python that knows nothing of the tool and read the old files from git. `TightTests` packs level land, hills, cliffs and pure noise and looks whether everything comes back.

**How long it takes** is the price: the processors work twice as long for the unpacking alone (all 14 maps for the eye 1.7 s and not 0.9; the largest one 0.2 to 0.3 s). So the work is cut into 16 strips that are read side by side, and heights and shares at the same time; before, one came after the other. And what comes next, how the ground leans, was made two to three times as quick in return, with the same numbers to the last bit (`Landscape.LeanAll`, `Halves`).

### The first match, as a player has it

The exported program for Linux, `--headless -- "--loads=Salt Coast"`, the map chosen at the moment of START, version 0.19 and this one in turn, 6 times each, the middle one:

| | 0.19 | Now |
| --- | ---: | ---: |
| The land is ready (unpacked, shaped and planted) | 0.93 s | 0.96 s |
| The world of the battle stands | 5.1 s | 4.2 s |
| All processors together, the whole program | 13.9 s | 12.2 s |
| A tick of the rules, 300 units (speed test) | 2.2 ms | 0.87 ms |

The gain comes from [quick code for players](#quick-code-for-players). Without it the new form of the maps cost 0.3 to 0.5 s here. On a computer with one or two free processors the land may be ready a little later than before.

## .NET

The game brings its own .NET, all of it: 186 files with the ones for mail, tables of data and XML. Our code asks for 59 of its 182 libraries (63 on Windows). `src/Holder/not-shipped.txt` names what stays out: 118 libraries, and what is only there for a debugger.

- **Whole files only.** Nothing is cut out of a library, and the ready code in them stays, because the game would start slowly without it ([smooth.md](smooth.md)).
- **A list of what stays out, and not of what goes along.** What a later .NET brings new is shipped until somebody writes it down.
- **It is taken out before .NET writes its own list** (`TidebreakWars.deps.json`). The program that starts .NET does not go on when a file of that list is missing. The way of .NET itself (ILLink, "trimming") was not taken: it writes our libraries anew too, and looks into them with rules of its own.
- **The check.** `tools/publish_check.sh` follows every reference from our code on, through .NET too, for all four kinds of computers. It also looks for names of libraries that stand in the code as a text, because .NET can load one by its name. Is something missing, it says `FAIL`, what, and who needs it. Then take that line out of the list. The export of `tools/release.sh` begins with this check.
- The `.pdb` files stay: with them an error in a report of a player says the line.
- `TidebreakWars.Holder`, a tool of the build, went along by mistake. It stays out now.

**A new library by its name** (`Assembly.Load`, `Type.GetType` with a text that is put together while the game runs) is the one thing that the check cannot see. Nothing does that now.

## Quick code for players

Found on the way: in every export so far, the rules, the saves, the films, the war for the coast, the commanders, the record and the network were built **for a debugger**. .NET makes quick code by itself only when the build is called `Release`, and Godot calls an export `ExportRelease`. The code of `game/` was not touched by this, because Godot sets it there. All tests ran with quick code, so nobody saw it. Now `src/Directory.Build.props` sets it, and `tools/publish_check.sh` looks. A tick of the rules takes 0.87 ms and not 2.2. What the rules work out is the same: the speed test compares it with a known number.

## Models

- **Twice the same.** 157 levels of detail in 146 models were the same as the next coarser one, byte for byte. The game fills a level that is missing with the next coarser one anyway (`UnitModels.LoadLevels`), so they went. `tools/same_levels.py` finds and removes them, `write_glb` in `tools/pack_models.py` does not write them any more, and `tools/check.py` looks.
- **One block.** The engine saves a model in blocks of 4 KB and packs each alone, which is hardly packed at all. `game/addons/tight` runs inside every export: it makes one block of the whole file, with the strongest zstd. The file says how large its blocks are, so the engine reads it as it is. The same is done with the fonts. The export says it in one line: `Tight: 342 models and fonts, 43376549 -> 29408382 bytes`. If this line is missing, the add-on did not run, and `tools/release.sh` stops: the game would work, and be 18 MB larger.
- **Plants** (`game/assets/nature/*.plant`) have the same numbers in another order: first the first bytes of all points, then all second ones. Of the corners only the steps are written. A fifth less.

**How it was proven:** a script loaded all 323 models before and after and made a sum of all points, normals, places on the picture and corners of all five levels as the game gets them: no difference. The same for the 35 plants.

## Limits, and what is left

- **The maps for the rules are there twice on the Mac** (5.9 MB), like all of our own libraries (9.5 MB together with GodotSharp). Links inside the app could save that. But the app is sealed when it is exported, so it would have to be sealed again after that, and only a Mac can try whether it still starts. A better way for the maps: as files in the package of the game instead of in the library.
- **The finest level of the scenery is hardly ever drawn**: `Scenery` shows the levels 1 to 3 and asks the finest only for its size. 4.3 MB before packing, perhaps 1.5 after. It was left, because pieces that break may be cut from it.
- **The conquest** has its heights in the new form too. Its colours are WebP.
- Mac and Windows were exported and looked through with the check, but not started: there was only Linux here.
