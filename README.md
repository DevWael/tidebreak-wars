<p align="center"><img src="design/shots/cover.jpg" alt="Tidebreak Wars: a warship and hovercraft run into a bay, and a walking giant waits on the beach" width="100%"></p>

# Tidebreak Wars

**A strategy game about a war for the coast, where the sea comes and goes.**

At low water the seabed is dry and your tanks drive across it. Some minutes later the sea is back, and warships sail over the same ground. Everybody can see the clock of the sea. The question is who uses it better.

| Low water | High water, the same place |
| --- | --- |
| ![Tanks on the dry sand before an old sea fort](design/shots/ebb.jpg) | ![Warships at the same place](design/shots/flood.jpg) |

It plays like the great base-building games of the 2000s: build a base, earn money, raise an army, and take the coast from your enemy.

## What is in it

- **Two unions and ten countries.** Each country has its own units, its own advantages, its own commander and its own big weapon.
- **More than 150 units and buildings:** tanks, soldiers, hovercraft, ships, submarines, aircraft, spies, airships, and walking giants.
- **Coasts from the Nile Delta to the northern fjords,** for up to eight players. Volcanoes wake up, storms pass, and night falls.
- **Four levels of computer opponents,** from Easy to Admiral. The harder ones plan better, and also earn more and break less easily; the menu says how much.
- **Alone or together:** single matches, teams, five campaigns, survival against waves, a daily challenge, a war for the whole coast, and a walking island. Friends in the same house can join over the network.
- **13 languages,** Arabic from right to left included.

<table>
<tr><td><img src="design/shots/fleet-day.jpg" alt="A fleet runs into a bay"></td><td><img src="design/shots/camera-airship.jpg" alt="An airship over an old fortress"></td></tr>
<tr><td><img src="design/shots/isle-rises.jpg" alt="The walking island stands up out of the sea"></td><td><img src="design/shots/rivals-page.jpg" alt="The ten commanders"></td></tr>
</table>

## Play

Download the newest version from the [releases page](https://github.com/DevWael/tidebreak-wars/releases) and unzip it.

| Computer | File | First start |
| --- | --- | --- |
| Mac with M1 or newer | `mac-apple` | See below |
| Older Mac | `mac-intel` | See below |
| Windows | `windows` | Start `TidebreakWars.exe` |
| Linux | `linux` | Start `TidebreakWars.x86_64` |

**First start on a Mac:** the game is not signed by Apple, so the Mac refuses it at first. Open the app once, close the message, then go to *System Settings → Privacy & Security* and press *Open Anyway*. Before macOS 15 a right-click on the app and *Open* is enough. After that it starts like any other app.

**Your first match:** press PLAY, choose a country and Easy, then START. Build a power plant, take the vent beside your base, and make your first tanks. The game shows you the way.

| Key | What it does |
| --- | --- |
| Left click, drag | Select |
| Right click | Move or attack |
| T | All units of the same type on the screen, twice: on the whole map |
| O | All your units on the screen, twice: on the whole map |
| Ctrl + 1 to 9, then 1 to 9 | Make a group and call it |
| Hold V | Shows what will flood and what will dry |
| Space | Go to where something happened |

All keys can be changed in the settings, and the whole game can be played with a controller.

## Start it from the source

You need [Godot 4.8, .NET version](https://godotengine.org/download) and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```sh
git clone https://github.com/DevWael/tidebreak-wars.git
cd tidebreak-wars
tools/play.sh
```

The first start takes some minutes, because the pictures are prepared. If Godot is not in `~/Godot48`, tell the script where it is: `GODOT=/path/to/godot tools/play.sh`. Godot can close by itself, very rarely, so the script starts a copy of it with a small repair, in `~/.cache/tidebreak` (220 MB); your Godot stays as it is. On a Mac it asks before it makes the copy, because the copy loses its internet mark and is signed on your computer. Without a yes, or with `AS_IT_COMES=1 tools/play.sh`, your Godot is started as it is.

## Build the game files

This makes the files you can give to somebody else: a zip for each kind of Mac, one for Windows and one for Linux. Any of the three systems can build for all of them.

**Once, before the first build:** install [Godot 4.8, .NET version](https://godotengine.org/download) and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Then open Godot and choose *Editor → Manage Export Templates → Download and Install*.

### All four at once, on a Mac or on Linux

```sh
tools/release.sh --build
```

The zips are then in `build/release-VERSION`. The script also needs `python3` and `zip`. If it does not find Godot, tell it where it is: `GODOT=/path/to/godot tools/release.sh --build`.

### One system by hand

In the folder of the game, with `godot` as the path to your Godot program. On a Mac that is usually `/Applications/Godot_mono.app/Contents/MacOS/Godot`. These two lines come first:

```sh
dotnet build game/TidebreakWars.csproj
godot --headless --path game --import
```

Then the one you want:

**Mac**

```sh
mkdir -p build
godot --headless --path game --export-release "macOS Apple" ../build/TidebreakWars-mac.zip
```

For a Mac with an Intel processor write `"macOS Intel"`.

**Windows**

```sh
mkdir -p build/windows
godot --headless --path game --export-release "Windows" ../build/windows/TidebreakWars.exe
```

**Linux**

```sh
mkdir -p build/linux
godot --headless --path game --export-release "Linux" ../build/linux/TidebreakWars.x86_64
```

A game built by hand is about 1.5 GB large, and the zip for the Mac 1.1 GB. The script packs the pictures tighter, so its zips are smaller.

**If you build on Windows,** use PowerShell and leave out the `-p` after `mkdir`. Take the Godot program that ends in `_console.exe`, so that you see what it does.

The game for the Mac is not signed by Apple. What to do at the first start on another Mac stands under [Play](#play).

## The project

The game is made with Godot and C#. The rules are a library of their own without graphics, so that thousands of matches between computers can be played to test them.

| Folder | What is in it |
| --- | --- |
| `game` | The Godot project: what you see and hear |
| `src` | The rules, saves and the computer opponents |
| `data` | The numbers of all units, weapons and countries |
| `tools` | Scripts that make models, sounds and pictures, and run the tests |
| `docs` | How everything works, and why |

**Want to know more?** [For those who build the game](docs/developers.md) · [All units and numbers](docs/object-reference.md) · [What is new](docs/releases) · [What comes next](docs/long-run.md)

## State

A hobby project, made for fun and not for sale. Version 0.32. The game is played and tested every day, and it changes quickly. Saved matches and replays only open in the version that made them.

## Made by

[DevWael](https://github.com/DevWael)

## License

[MIT](LICENSE) © 2026 Ahmad Wael. You may use, change and share the game, as long as the copyright line stays with it.

Some files come from others and keep their own license: the music (CC BY 4.0), the fonts (OFL), and the sounds and voices made by a computer. [Here is the list](docs/sources.md).

## Thanks

Music by Kevin MacLeod (CC BY 4.0). Flags from [country-flags](https://github.com/hampusborgos/country-flags). Sounds made for this game. The voices are made by a computer. The [whole list](docs/developers.md#sounds).
