# Tidebreak Wars

A real-time strategy game where the sea floods and drains the map every five minutes. Tanks attack across the dry seabed at low tide, fleets sail over the same ground at high tide, and everyone can see the clock.

![Concord tanks cross a sandbar while the tide rises](design/art/battle-rising-tide.jpg)

**Status:** stage 2, the tide toy. One small match against the computer is playable, with simple shapes.

## Start here

| Read this | For |
| --- | --- |
| [Game design](docs/game-design.md) | What the game is, why, the build plan, risks and decisions |
| [Object reference](docs/object-reference.md) | Every unit, building, weapon, rule and number |
| [Screens and art](design/README.md) | Menus, battle HUD and the target look |
| `data/` | The reference's tables as CSV files |

If they disagree, the object reference wins on numbers and the game design wins on intent.

## The plan in short

1. **Speed test (passed):** 300 grey boxes finding paths while the sea moves. An Apple M1 Pro drew 600 at 103 frames a second.
2. **Tide toy (being tested):** one map, one tank, one hovercraft, one ship. Is the tide fun?
3. **First playable:** two factions, Tier 1 and 2, against the computer.

Each stage has a gate to pass before the next one starts. See the [build plan](docs/game-design.md#build-plan).

**Engine:** Godot 4 with C#. The game rules live in their own C# library with no Godot code, so the project can move to Unity if the speed test fails.

## Play it

Download the newest build from the [releases page](https://github.com/DevWael/tidebreak-wars/releases), or open the `game` folder in Godot 4.8 (.NET version) and press Play. You need the .NET 10 SDK for the second way.

Hold vents to earn points. The vents lie on the seabed: dry land at Ebb, sea at Flood. The first side to 1,000 points wins, which takes about 10 minutes.

**Controls** follow the default keys of Red Alert 3. The start screen and the pause screen list them all. Two keys are ours: **B** sends units to safe ground and holding **V** shows what floods and dries.

## Code

| Folder | What it is |
| --- | --- |
| `src/Rules` | All game rules. Whole numbers only, no Godot. `World` holds the units, `Match` the vents and points, `Bot` the computer player |
| `src/SpeedTest` | Runs matches without graphics: crowds for speed, bots for balance |
| `game` | The Godot project: drawing, sound, mouse and keys, menus |
| `tests` | Automatic tests for the rules |

```sh
dotnet test tests/Rules.Tests
dotnet run -c Release --project src/SpeedTest -- bots 20                # computer against computer, 20 matches
dotnet run -c Release --project src/SpeedTest -- crowd 300 5 2          # units, minutes, replays
godot --path game -- --selftest                                         # plays with mouse and keys, checks the reaction
godot --path game -- --speedtest                                        # frame rate with 300 and 600 units
```

A match is fully described by its seed and its orders. After each match the game saves both in `last-match.txt` in its user data folder, so a strange moment can be played again.

## Sounds

| What | Made from | Licence |
|---|---|---|
| Effects, engines, sea, buttons | Recordings in the Sonniss GDC Game Audio Bundles, layered and mixed by `tools/sounds/recipes` | Free in finished games, no credit needed, not for AI training |
| Music | Nine tracks by Kevin MacLeod, levelled and trimmed | CC BY 4.0: the credit in `game/sounds/credits.txt` must stay in the game |
| Unit crews and announcer | Computer voices, Kokoro-82M | Apache 2.0 |

**Before the game is shared or sold:** the recordings were taken from copies on archive.org, and Sonniss does not license copies uploaded by others. Download the bundles from sonniss.com/gameaudiogdc and rebuild the effects from those. Check too whether the shop asks you to mention computer-made voices.

`tools/sounds/install.sh` gives all finished sounds the same loudness and copies them into the game. How loud each one plays is set in one list, `Level` in `game/Sounds.cs`. To measure the whole mix, record a match with `godot --path game --fixed-fps 10 --write-movie match.avi -- --reel=120` and run `tools/sounds/mix.py` on its sound.

If you change the rules, run `crowd 300 5 1` and copy the new fingerprint into `Expected` in `game/SpeedTest.cs`.

**Known limits:** no fog of war and no base building yet, so the RA3 keys for selling, repairing and the build tabs only show a message. In a packed crowd of 300 units about 8% of unit time is spent stuck in traffic; in a normal match of up to 72 units it is about 5%.

## Document tools

These need Python 3 and nothing else.

```sh
python3 tools/extract_data.py   # rebuild data/ after changing the object reference
python3 tools/check.py          # check that docs, data and screens agree
python3 tools/pacing.py         # estimate when each faction reaches each tier
```

## Known gaps

- **3D asset pack:** the reference and catalogue describe models, textures and data files that are not in this repository yet. Add them under `assets/` with Git LFS.
- **Name:** another game called TIDEBREAK is already on Steam. Get a trademark check for Tidebreak Wars before anything goes public.
- **Balance:** all numbers come from calculation. Nothing has been playtested by people.
