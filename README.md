# Tidebreak Wars

A real-time strategy game where the sea floods and drains the map every five minutes. Tanks attack across the dry seabed at low tide, fleets sail over the same ground at high tide, and everyone can see the clock.

![Concord tanks cross a sandbar while the tide rises](design/art/battle-rising-tide.jpg)

**Status:** design, plus a technical speed test. There is no playable game yet.

## Start here

| Read this | For |
| --- | --- |
| [Game design](docs/game-design.md) | What the game is, why, the build plan, risks and decisions |
| [Object reference](docs/object-reference.md) | Every unit, building, weapon, rule and number |
| [Screens and art](design/README.md) | Menus, battle HUD and the target look |
| `data/` | The reference's tables as CSV files |

If they disagree, the object reference wins on numbers and the game design wins on intent.

## The plan in short

1. **Speed test (in progress):** 300 grey boxes finding paths while the sea moves. The rules pass; the frame rate still needs a PC with a graphics card.
2. **Tide toy:** one map, one tank, one hovercraft, one ship. Is the tide fun?
3. **First playable:** two factions, Tier 1 and 2, against the computer.

Each stage has a gate to pass before the next one starts. See the [build plan](docs/game-design.md#build-plan).

**Engine:** Godot 4 with C#. The game rules live in their own C# library with no Godot code, so the project can move to Unity if the speed test fails.

## Speed test

| Folder | What it is |
| --- | --- |
| `src/Rules` | The game rules: tide, map, path planner and movement. Whole numbers only, no Godot |
| `src/SpeedTest` | Runs matches without graphics and compares replays |
| `game` | The Godot 4.8 project that draws the match and measures the frame rate |
| `tests` | Automatic tests for the rules |

You need the .NET 10 SDK, and Godot 4.8 (.NET version) for the `game` folder.

```sh
dotnet test tests/Rules.Tests
dotnet run -c Release --project src/SpeedTest              # 300 units, 20 minutes, 10 replays
dotnet run -c Release --project src/SpeedTest -- 600 5 2   # units, minutes, replays
```

If you change the rules, the match result changes too. Run `dotnet run -c Release --project src/SpeedTest -- 300 5 1` and copy the new fingerprint into `Expected` in `game/SpeedTest.cs`.

**Known limits:** ships use a round shape for collisions, so long hulls overlap. Units spend about 4.5% of their time stuck in traffic, mostly on ramps.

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
