# For those who build the game

Everything that stood in the first page of the project until December 31, 2026: where to read what, how to play from the source, the code, the tools, the sounds, the release. The first page itself is short now and is for people: [README](../README.md).

<img src="../game/icon/icon.png" width="128" alt="The icon: a white and blue tank in front of a great wave">

A real-time strategy game where the sea floods and drains the map every eight minutes. Tanks attack across the dry seabed at low tide, fleets sail over the same ground at high tide, and everyone can see the clock.

![Concord tanks cross a sandbar while the tide rises](../design/art/battle-rising-tide.jpg)

| The game today, at low water | The same place at high water |
| --- | --- |
| ![Storm Coast at low water: tanks on the dry sand before the old sea fort](../design/shots/ebb.jpg) | ![The same place at high water: warships where the tanks were](../design/shots/flood.jpg) |

You build a base and your own army. Naval yards stand in the harbour, and sea legs lift a building above the water:

| A base at low water | The same base at high water |
| --- | --- |
| ![A base on high ground, ships at the naval yard, an extractor on legs on the dry shore](../design/shots/base-ebb.jpg) | ![The same base when the sea has come in](../design/shots/base-flood.jpg) |

Clouds lie over the map at first. They pull back where your units go:

![The first seconds of a match: the own shore, a place for the first plant, and clouds over everything else](../design/shots/hidden.jpg)

**Status:** version 0.36. Matches of up to eight sides against the computer or together with friends, five campaigns, the war for the coast, survival, the walking island and a daily challenge, in 13 languages.

Where the game is going, and who builds what: [docs/roadmap.md](roadmap.md).

## Start here

| Read this | For |
| --- | --- |
| [Game design](game-design.md) | What the game is, why, the build plan, risks and decisions |
| [Object reference](object-reference.md) | Every unit, building, weapon, rule and number |
| [The rules, for builders](rules.md) | Units, orders, players and matches in the code, and how to add a unit |
| [Screens and art](../design/README.md) | Menus, battle HUD and the target look |
| [Saved matches](saves.md) | How a match is saved and goes on, what a new field needs, and what replays can use |
| [The armoury](armoury.md) | The hall with every unit and building, the range, and how its small models are made anew |
| [Replays](replays.md) | How the last 20 matches are kept and shown again, and how one jumps in them |
| [Controls](controls.md) | The keys and the mouse next to those of Red Alert 3, what can be changed, and where it is in the code |
| [Controller](controller.md) | What every button of a controller does, what was decided, and how it works |
| [Models made with Blender](models.md) | What makes a model better from the normal height, and how to make one |
| [Soldiers](soldiers.md) | How everybody who walks is made and moves, what it costs, and how to make a new one |
| [The music of the battle](battle-music.md) | What the music tells of a match, how bars are joined, and the pieces in numbers |
| [The sound](sound.md) | What is heard when too much happens at once, and how to measure it without ears |
| [Shots and hits](firepower.md) | What every weapon looks like from the barrel to where it lands, with marks, limits and the shooting range |
| [Things break](destruction.md) | How buildings, ships, vehicles, trees and the ground break and burn, what it costs, and how to take pictures of it |
| [Trees, bushes and grass](nature.md) | What grows on which map, how it is drawn, and how to add a plant |
| [Words of the game](wording.md) | The rules for every text, voice and sound, and one name for each thing. Read it before you write a text |
| [The narrator](narrator.md) | What the voice of your country says, when, and how it is kept from talking too much |
| [Weight](weight.md) | How vehicles, ships, aircraft and buildings lean, rock and roll, how the shader is told, and what it costs |
| [Alive](alive.md) | Vehicles at rest, the people in their hatches, the dirt they carry, the shade under them, what it costs, and how to give a new one a lid |
| [Smooth](smooth.md) | What a picture costs, what costs most, what was made cheaper, and how to look again |
| [Light](light.md) | HDR: what shines above white and how that is measured, why the mirror in the sea and Fsr2 stayed out, why there is no ray tracing, and ten things to look at |
| [Smaller parts of the download](download-parts.md) | How maps, .NET and models are packed, what to run after a change, and the check |
| [Your record](record.md) | What the game saves about finished matches, and how to add to it |
| [Medals](medals.md) | The 24 medals, how each is won, and how to add one |
| [Sharp battles](sharp-battles.md) | Twelve small battles with stars, their tricks, what was decided and measured |
| [Missions](missions.md) | The story, how to write a mission, what was decided and measured |
| [A name that others know](own-name.md) | The own name and crest, where they are seen, how they travel |
| [Missions with a friend](missions-together.md) | Which missions two can play, who does what, how such a file is written |
| [Station Eleven](station-eleven.md) | The third campaign: its story, its decisions and numbers |
| [Station Twelve](station-twelve.md) | The fourth campaign, on an Egyptian shore: its story, its decisions and numbers |
| [Giants](giants.md) | The walking fortress of each union: its rules, how computers use it, its models, and what was measured |
| [King of the harbour](harbour.md) | One place to hold for ten minutes: the rules, where the harbours lie, and what was measured |
| [Daily challenge](daily.md) | How a day is made from its date, its special rules, and why every day can be won |
| [Survival](survival.md) | The waves: what comes and when, what ends them, the levels, and what was measured |
| [The walking island](walking-island.md) | An island that stands up and walks to your shore: its acts, its parts, how it is made, and what was measured |
| [Powers of the commander](powers.md) | Points from battle, two choices in a match, what each power does, how it is measured |
| [A plan together](war-plan.md) | Arrows, rings and crosses that friends draw on the ground, and what allied computers do about them |
| [From minute five to minute fifteen](middle-game.md) | The middle of a match: when the sea opens the way, and how a match that is decided ends |
| [Teams on the screen](teams.md) | The choice of up to eight players, the colours and signs of the teams, and what happens when one falls |
| [How the screens are judged](ui-review.md) | What good menus and a good battle screen are, and how they scored |
| `data/` | The reference's tables as CSV files, for people. `data/game/` holds the numbers the game loads |

If they disagree, the object reference wins on numbers and the game design wins on intent.

## The plan in short

1. **Speed test (passed):** 300 grey boxes finding paths while the sea moves. An Apple M1 Pro drew 600 at 103 frames a second. The real models have not been measured on that computer yet; see [Graphics and speed](#graphics-and-speed).
2. **Tide toy (being tested):** one map, one tank, one hovercraft, one ship. Is the tide fun?
3. **First playable:** two factions, Tier 1 and 2, against the computer.

Each stage has a gate to pass before the next one starts. See the [build plan](game-design.md#build-plan).

**Engine:** Godot 4 with C#. The game rules live in their own C# library with no Godot code, so the project can move to Unity if the speed test fails.

## Play it

Download the newest build from the [releases page](https://github.com/DevWael/tidebreak-wars/releases), or open the `game` folder in Godot 4.8 (.NET version) and press Play. You need the .NET 10 SDK for the second way, and the first start takes some minutes while Godot prepares the models and textures.

**The menus.** PLAY opens the match set-up: your country and the computer's, the kind of match, the map, clouds or a known map, big weapons, and how well the computer plays. A click on the map takes a start place, and a row of eight colours is below your commander. At the right stands who plays: up to seven computers, friends and enemies, each with a country, a colour, a start place, a level and a team ([how](teams.md#the-choice-before-the-match)). SURVIVAL at the top is twenty waves against your base, alone or with a friend ([how](survival.md)). It remembers what you chose, and QUICK MATCH starts that match again at once. HOW TO PLAY shows the four phases of the sea and the way to the first tank, and on a second page all keys. While a match loads, the screen says who plays against whom, what is being done and how far it is, and gives a tip. Ten countries stand in two unions, NATO and the Soviet Union, and each does one thing better than the others: see [Two unions, ten countries](countries.md).

![The match set-up: ten countries, the shores, the computer and the rules of the match](../design/shots/start.jpg)

Every country has its own paint, and its flag flies over its base. Marks on hulls and roofs have the colour that each player has chosen. Yours are plain; those of an enemy have dark bars, and are diamonds on the small map. A switch in the settings shows you blue, allies green and enemies red.

![Dark tanks of Egypt against French ones in camouflage](../design/shots/countries.jpg)

**Big weapons.** With a Radar Uplink you can build a missile silo. Everybody sees where it stands and how long it still needs: five minutes for the first strike, six for each later one. Press Shift+O when it is ready and choose a target. Everybody sees the red area and has 15 seconds to leave it. Fallout stays for a minute on high ground, and until the sea comes on low ground. The match set-up can forbid all of it.

Every country also has a weapon of its own: rods from orbit, three missiles from a submarine, a railgun and a burning beam that you lead with the mouse, a storm of lightning, the largest bomb from a giant bomber, sixty rockets, a wall of water, a storm of volcanic ash, and a swarm of drones. All ten are measured to be about equally strong. [How they work](countries.md#weapons-of-mass-destruction).

![The ten national weapons at work](../design/shots/weapons.jpg)

Above: the United States, France, Germany, Pakistan and Ukraine. Below: Russia, China, Egypt, North Korea and Iran.

| The launch | One second after the hit |
| --- | --- |
| ![A missile leaves its silo](../design/shots/launch.jpg) | ![The fireball and the shock wave over the enemy's base](../design/shots/nuclear.jpg) |

There are two kinds of match:

- **With bases** (new): your Harbour Command makes buildings. A Fusion Plant gives power, brine extractors on vents you hold earn money (with more than two start places gold and oil do too), Barracks, War Hangar and Naval Yard make units. Destroy every enemy building that makes something. On low ground a building stops at high water, unless it stands on sea legs.
- **Vents only:** free units every 30 seconds. The vents lie on the seabed, dry land at low water and sea at high water. Each one you hold earns a point a second. The first side to 1,000 points wins, which takes 6 to 8 minutes. They lie in other places in every match, three or four of them, so you have to look for them. The minimap says how many you have found.

**Unlimited money** is one of the rules of a match with bases: Rules, on the match set-up. Nobody runs out of money then, the computer included. Building still takes its time. An army has no limit, with money or without.

**Infantry and engineers.** Riflemen are cheap and hold ground, missile teams beat tanks and ships, and tanks drive over both. Engineers take an enemy building that is below half of its health, and repair yours: right-click the building. At high water infantry swims, but it cannot fight in the water. 

**Aircraft.** The Barracks launch the Gull, a scout drone that looks over every cliff. An Airfield has room for three jets: the Kestrel clears the sky, the Nightjar drops two bombs and flies home to load. The Soviet Airship Mast has room for two Comets, fighters that are tougher and slower than the Kestrel. Skyguard batteries and frigates shoot them down. [All units](armies.md) and what beats them.

**Your first base.** Power first, then an extractor on the vent beside your base: stand on a vent for 6 seconds to take it. An extractor pays 720 a minute and has paid for itself after 100 seconds; one War Hangar uses up what six of them earn. While the seabed is dry, let hovercraft or tanks stand on the salvage in the golden rings. Wrecks are money too, also a ship that sank at high water. The Radar Uplink opens the Halberd tank and the Lamplighter frigate. A match takes 20 to 25 minutes.

![A base with the build menu, and a Foundry making a Mule](../design/shots/base.jpg)

The first match with a base shows hints from the first power plant to the first tank. They switch themselves off after it, and come back in Settings, View.

**The build menu** sits under the minimap: E structures, R defences, Y vehicles, I ships. Click a picture to order, Shift-click for ten units, right-click to take one back. Rest the mouse on a picture for its price, time, strong and weak sides. What is missing for a locked one stands on its picture. The tab of a page shows with a thin bar what is being made there, and is green when a building is ready. That one waits until you find a place for it: green ground stays dry, amber floods, blue is always deep, and red says why not. F puts it on sea legs. Every unit says whether it will be ready in time for the tide. Z sells, C repairs, and a right-click with a factory selected sets where its new units go.

**The unit card** at the bottom shows a tile for each type you selected, with a small bar for every single unit. Click a tile to keep only that type. The buttons for orders and stances have their keys on them. A selected factory shows what it makes now and what waits behind it.

**What happens elsewhere** is told by the narrator and by a ring on the small map. The Space key goes there, again: to the event before.

**Settings** are in the first menu and on the pause screen (Esc): graphics, video, sound, gameplay, view and controls. Every change works at once, and a panel beside the list says what the setting does. **Gameplay** has the speed at which a match starts, the speed of the sea, how many things each of your buildings makes at the same time, what new units do without orders (guard, aggressive or hold ground), whether they use every ability by themselves, a pause when another window is in front, and whether your matches are saved in your record. **View** has health bars, hints, bright flashes and the like, and the distance, the angle and the rotation of the camera. "Find the best for me" measures the computer and chooses the graphics preset. The **speed test** is beside it; both are only there when no match is running.

**The speed of the sea** is in Settings, Gameplay, and in the rules of the match set-up. Both change the same choice, and it holds for the next match that starts, for you and for the computer. A whole tide takes 8 minutes (Normal), 16 (Slow, which the game chooses until you change it) or 32 (Very slow). Or switch it off: at low water tanks go everywhere and ships only in deep channels, at high water ships and hovercraft go everywhere and tanks stay on high ground.

**After a match** you see both sides next to each other: points or money, vents taken, and what was lost in battle and to the sea. "Playtest notes" asks three questions and copies the whole report.

**Saved matches:** Ctrl + S (on a Mac Command + S) saves at any moment and Ctrl + O loads it; F5 and F9 do the same. With a name it goes through Esc, Save. The game also saves by itself every three minutes and when you leave, and CONTINUE on the first screen goes on from there. [What counts, and how it works](saves.md).

**Controller:** the whole game can be played with one. The first press takes it, the first move of the mouse gives it back. [More](controller.md).

**The armoury:** ARMOURY on the first screen leads into a hall by the sea where every unit and building stands. Go near, turn it, paint it for another country, and take it to the range to shoot at high or low water. [More](armoury.md).

**Replays:** the last 20 matches are kept by themselves, and REPLAYS on the first screen shows them again: from half to 16 times as fast, from any moment, with the sight of each team or of all. [More](replays.md).

**Your record** is on the first screen: matches, wins and losses by country, level, map and kind of match, the fastest win, the longest match, what the sea took, and your last matches. The result says when something was a new best. A match that you leave does not count. It is saved [on your computer](record.md), and you can delete it there.

![Your record: totals, a table by country, and the last matches](../design/shots/record-page.jpg)

**Medals:** 24 of them, from bronze to pearl, and many are about the tide. New ones show on the result, and the page of your record says how far you are with each. [All medals and how to win them](medals.md).

![The medals: four ranks of six, some won and some with a bar for what is still missing](../design/shots/medals-page.jpg)

**Four levels.** The units are equally clever at every level; the commander is not. The table is for matches with vents only. With bases a simpler opponent builds, with the same money and sight as you: the better its level, the faster it expands and the sooner it attacks (Hard and Admiral after about 5 minutes, Easy after 10). Against a person Easy also keeps its army small for the first 12 minutes: [docs/first-hour.md](first-hour.md#easy-for-a-beginner).

| Level | How it leads | Units in each wave | Largest army |
| --- | --- | --- | --- |
| Easy | Looks every 6 seconds, sees 40 seconds ahead, sends at most 10 units out, forgets the tide and never repairs | 3 | 30 |
| Medium | Looks every 2 seconds, knows the tide, sends hurt units home | 4, like you | 36, like you |
| Hard | Looks every second, thinks of your best answer, learns where you go and how well you fight | 4, like you | 36, like you |
| Admiral | Like Hard, with more orders and more plans | 5 | 42 |

**Controls** are the keys of Red Alert 3. HOW TO PLAY and the pause screen list them all, and every key can be changed in Settings, Controls. The camera options are there too: zoom towards the mouse, scroll at the edge, speed. Its manual leaves some keys free, and those are ours:

| Key | What it does |
| --- | --- |
| **Shift** + any order | The order waits behind the others. The real way of the whole queue is drawn, with the time of arrival at each step. It turns red where the sea gets there first |
| **Space** again | Steps back through the last events, not only the newest |
| **Shift** + number, **Ctrl + Shift** + number | Adds the group to the selection, adds the selected units to the group |
| **B** | Units go back to safe ground |
| Hold **V** | Shows what floods and what dries |
| **Shift + V** | A step in the queue: wait for the sea, then go on. Tanks wait for low water, ships for high water |
| **M** | Patrol: click a point, with Shift more of them. They go there and back and fight on the way. A click on the start makes it a circle. What the sea closes is left out |
| **Alt + M** | Lay mines, with engineers on land or a warship at sea. Drag a line, with Ctrl an area, or click for a few |
| **/**, or right-click a friend | Escort: they stay with him, at his speed, and protect him. With the key also a building |
| **P** | The match stands still while you look around and give orders |
| **,** and **.** | Slower and faster: 0.5, 0.75, 1, 1.5, 2, 4, 8 and 16 times. A computer that cannot keep up plays as fast as it can |
| **Ctrl + F** | Units use their ability by themselves, or stop doing so |
| **Ctrl + C** | Badly hurt units drive to repair by themselves, or stop doing so |

## Code

| Folder | What it is |
| --- | --- |
| `src/Rules` | All game rules. Whole numbers only, no Godot. `World` holds the units and buildings, `Match` the vents, points and what players own. `World.Mind.cs` is how a unit thinks for itself, `Bot` is the computer player and `Forecast` the future it imagines. `Vision` and `TeamView` say what one side sees and remembers |
| `src/Saves` | Saves a match with everything in it, and the files and the folder of the saves. No Godot |
| `src/Record` | What is saved about finished matches, and the totals counted from it. No Godot |
| `src/Commanders` | What the commanders of the enemy say and when: see [docs/commanders.md](commanders.md). No Godot. How each of them fights: [docs/characters.md](characters.md) |
| `data/game` | One row for each type of unit (`units.csv`), and what each kind of damage does to each kind of armour. They are built into the rules, so change a number and build again |
| `src/SpeedTest` | Runs matches without graphics: crowds for speed, bots for balance |
| `game` | The Godot project: drawing, sound, mouse and keys, menus |
| `game/assets` | Models and textures, made from the asset pack by `tools/pack_models.py`, from the scripts in `tools/models` by `tools/make_models.py`, or with Blender by `tools/blender/make.py`; the clouds by `tools/make_clouds.py`, the pictures behind the menus by `tools/menu_art.sh`, and the pictures of the units by `tools/portraits.sh`. Do not edit them by hand |
| `tools` | Scripts that make the assets, sounds and data tables, and pictures for checking the look |
| `tests` | Automatic tests for the rules |

```sh
dotnet test tests/Rules.Tests
dotnet run -c Release --project src/SpeedTest -- bots 20                # computer against computer, 20 matches
dotnet run -c Release --project src/SpeedTest -- ladder 40              # does each level beat the one below?
dotnet run -c Release --project src/SpeedTest -- countries 200 Medium plain   # is every country equally strong?
dotnet run -c Release --project src/SpeedTest -- powers 16              # how much does each big weapon destroy?
dotnet run -c Release --project src/SpeedTest -- scripts 20             # can a beginner beat Easy?
dotnet run -c Release --project src/SpeedTest -- beginner 64            # and with bases? What does his army die of?
dotnet run -c Release --project src/SpeedTest -- talk 20 story          # what the enemy commanders say, and when
dotnet run -c Release --project src/SpeedTest -- missions nine1 story     # plays a mission and tells what happens
dotnet run -c Release --project src/SpeedTest -- war 300                # speed while everybody fights
dotnet run -c Release --project src/SpeedTest -- crowd 300 8 2          # units, minutes, replays
godot --path game -- --selftest                                         # plays with mouse and keys, checks the reaction
tools/selftest.sh                                                       # the same in parts side by side, on a computer without a screen
godot --path game -- --speedtest                                        # frame rate of a battle on every map, and what costs the time
tools/look.sh pictures "300,150,135,205,start;3400,225,201,120,flood"   # pictures of a match, see below
tools/screens.sh pictures                                               # a picture of every menu and of the battle screen, see docs/ui-review.md
```

A match is fully described by its set-up (seed, players, options) and its orders. After each match the game saves both in `last-match.txt` in its user data folder, so a strange moment can be played again.

## Flags

The ten flags in `game/assets/flags` are drawings in the public domain, from [country-flags](https://github.com/hampusborgos/country-flags) (taken from Wikimedia Commons). `tools/flags.gd` makes the files.

## Sounds

| What | Made from | Licence |
|---|---|---|
| Effects, engines, sea, buttons | 169 files made with OpenAI sound generation, own synthesis and processing, for this game | Under the terms of OpenAI for the account that made them |
| Gulls and the launch of seven great weapons | `tools/sounds/gulls.py` and `tools/sounds/launches.py`: calculated, and for three launches finished files of the game under them. See [own-sounds.md](next/own-sounds.md) | Our own; for these three also as above |
| Music | Nine tracks by Kevin MacLeod, levelled and trimmed | CC BY 4.0: the credit in `game/sounds/credits.txt` must stay in the game |
| Drums, low tone and blow under the music of the battle | `tools/sounds/score.py`, made out of nothing | Our own |
| All voices in English, Arabic, Spanish, Portuguese and Turkish | Computer voices, OpenAI sound generation, from the words in `game/languages/voices` | Under the terms of OpenAI for the account that made them. Tell players that the voices are computer-made |
| All voices in Chinese | Computer voices, Kokoro-82M-v1.1-zh | Apache 2.0 |

**Before the game is shared or sold:** no file of the game comes from the Sonniss bundles any more. The old ones are still in the history of the repository, so a public repository has to begin with a new history, or with one from which they are cut: [own-sounds.md](next/own-sounds.md). Check too whether the shop asks you to mention computer-made sounds and voices. The scripts in `tools/sounds/recipes` for effects (`battle.py weapons.py powers.py sea.py`) belong to the sounds before December 26, 2026: do not install what they make.

`tools/sounds/install.sh` gives all finished sounds the same loudness and copies them into the game. How loud each one plays is set in one table, `game/SoundTable.cs`, with what gives way when too much happens at once. New files are found by their names: see [docs/sound.md](sound.md). To measure the whole mix, record a match with `godot --path game --fixed-fps 10 --write-movie match.avi -- --reel=120` and run `tools/sounds/mix.py` on its sound.

`bots` also prints one fingerprint for all its matches: it stays the same as long as a change alters nothing in the game. If you change the rules on purpose, a rules test (`tools/rules_test.sh Crowd`) tells the new number for `Crowd.Expected`, with which the speed test of the game compares.

### Graphics and speed

| Preset | Smooth edges | 3D picture | Extras |
| --- | --- | --- | --- |
| Ultra | 8x | as many points as 3840 x 2160 | as High, with shade in corners and finer shadows and unit models |
| High (default) | 4x | as many as 2560 x 1440 | soft shadows, glow, the finest unit models |
| Medium | 4x | as many as 2240 x 1260 | glow, full water, fewer plants and less smoke |
| Low | a cheap filter | as many as 1920 x 1080 | none, smaller shadows, simple water |

The 3D picture has a fixed number of points, whatever the screen has, and is enlarged with sharp edges to fill the window. In a smaller window it has the points of the window.

Each part can also be set on its own in Settings. `game/Video.cs` lists all settings, their texts and presets.

The panels and texts are always drawn at full sharpness. The choice is kept in `graphics.cfg` in the user data folder. What a player chose stays: a battle under 40 pictures a second may take a little smoke and some plants for a moment, and gives them back. Where nobody ever chose anything, the game looks for the right level by itself, not while a battle goes on, and says so when one can see it: [the order](speed.md#what-a-slow-computer-loses). "Keep the game smooth" switches both off.

"Find the best for me" tries a battle with 300 units from High downwards, with fewer and fewer points, and keeps the first picture that is fast enough. The **speed test** beside it does the same without keeping it, looks at every picture of a battle, and measures what each part of the picture costs. It takes one minute, copies its report and saves it as `speed-test.txt`. It also proves that this computer plays exactly the same match as every other one. [How to read the report](speed.md), and what a new shader or map may ask of the graphics card.

On a Mac with a Retina screen Godot counts real pixels, so a full-screen window on a 16-inch MacBook Pro is about 3456 x 2160.

### Pictures without a graphics card

`tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME[,TURN];..." [WIDTHxHEIGHT] [options]` plays a match between two bots, jumps to each moment and saves what the camera sees. It uses the same renderer as a Mac, in software. A tick is 1/20 second and a tide lasts 6,000 ticks; X and Z are metres on the 448 x 400 map; zoom 55 is closest, 205 normal and 330 farthest. `--quality=Medium` shows another graphics level. `METHOD=gl_compatibility` in front of the command shows the renderer for old computers. `--fog` shows only what the blue side has seen.

### Models and textures

The original pack (`Tidebreak-GameReady-v3`, about 2 GB) is not in this repository. The small files in `game/assets` (about 40 MB) are made from it and are in normal Git, without LFS:

```sh
pip install numpy pillow
python3 tools/pack_models.py /path/to/Tidebreak-GameReady-v3            # everything
python3 tools/pack_models.py /path/to/Tidebreak-GameReady-v3 halberd    # one object
godot --headless --path game --import                                   # then let Godot compress the textures
```

The script joins the parts of a model into one mesh for each level of detail, so that hundreds of units are drawn in a few calls, and packs four textures into two. Units and scenery to include are listed at its top.

**Models without the pack.** Many units and buildings are made by scripts in `tools/models`, one function for each. `tools/shapes.py` has the shapes and the kinds of paint, `tools/model_parts.py` the wheels, tracks and hatches, and `tools/sky.c` measures the shade (it needs a C compiler; without one it takes minutes, and the shade differs a little). The same script always gives the same files:

```sh
python3 tools/make_models.py panther                 # one model; --quick for a first look
tools/model_views.sh FOLDER panther --wear=egypt     # from the front, behind, above, and as small as on the field
tools/portraits.sh                                   # then new pictures for the menus: MODELS=panther takes only this one
```

### Release

```sh
tools/release.sh            # builds for Mac, Windows and Linux, packs, asks, and puts it on the releases page
tools/release.sh --build    # builds and packs only, into build/release-VERSION
```

It needs the export templates of Godot, and `gh` for the last step. The version stands in `game/project.godot` and `game/export_presets.cfg`; the text of the release is `docs/releases/VERSION.md`, its first line is the title. One system alone: `godot --headless --path game --export-release "macOS Apple" ../build/TidebreakWars-mac-apple.zip`.

**The icon.** `design/icon/icon.png` is the picture, `icon-small.png` a version with fewer details for 16 and 32 pixels. `python3 tools/app_icon.py` makes the Mac icon with its round corners and the small picture for windows from them; the Windows icon `game/icon/icon.ico` comes ready from the artist. `project.godot` names all three.

The build also makes the pictures smaller for the download and says when a package has grown by more than 5 %: [docs/download.md](download.md). The first time this takes about six minutes more on four processors; it was not measured on a Mac.

There are two Mac packages, one for Apple processors (M1 and newer) and one for Intel. Both hold BPTC textures only, which every Mac with macOS 13 can read. For Apple processors alone Godot would take ASTC, and `game/addons/tight` puts BPTC there: [why](download.md#two-packages-for-the-mac).

## How the computer thinks

Nothing follows a script. A unit near the enemy compares the places around it twice a second: what it would destroy there, what it would lose, and whether the sea lets it leave again. The commander sorts units into groups, plays many plans forward in a rough copy of the match and orders the best one. The [object reference](object-reference.md#unit-ai-and-control) has the formulas and the numbers.

A player's order always wins. Ctrl + F lets selected tanks use Lock Down by themselves, Ctrl + C lets hurt units drive home for repairs.

**The hidden map:** you see what your units see. The rest lies under clouds until somebody goes there, and ground out of sight loses its colour. From a cliff you see down, from below you do not see up, and at high water ships and hovercraft look over the cliffs. The computer lives by the same rules. "The land: Known" in the match set-up takes the clouds away; the enemy stays hidden then too. For the rules in code see [docs/rules.md](rules.md#sight).

**Wild land:** once or twice in a match the land of every large map and every new coast does something great: a volcano wakes, a mountain falls into the sound, a whirlwind crosses the reef, a wall of sand goes over the desert, a ghost ship runs up the shore, a wood burns down. A sign beside the tide clock says so 75 seconds before, and each leaves gold behind ([docs/wild.md](wild.md)).

**Weather:** fog, rain, snow and sand come over the map now and then, the same for everybody, and a sign beside the tide clock says so a minute before. The mouse on it shows what it takes. "Weather" in the match set-up: none, sometimes or often.

**Day and night:** "Time of day" in the match set-up: day, dusk, night, or day and night in turn. In the dark units see less far, submarines and spies are found later, and aircraft need light on their target. A base with power lights itself. The mouse on the sign beside the tide clock shows the numbers. For the rules in code see [docs/rules.md](rules.md#day-and-night).

**Known limits:** in a packed crowd of 300 units about 5% of unit time is spent stuck in traffic; in a normal match with bases it is below 1%.

## Document tools

These need Python 3 and nothing else.

```sh
python3 tools/extract_data.py   # rebuild data/ after changing the object reference
python3 tools/check.py          # check that docs, data, the numbers of the game and the screens agree
python3 tools/pacing.py         # estimate when each faction reaches each tier
```

## Known gaps

- **Name:** another game called TIDEBREAK is already on Steam. Get a trademark check for Tidebreak Wars before anything goes public.
- **Balance:** the numbers come from thousands of matches of computers. Few people have played it so far.
