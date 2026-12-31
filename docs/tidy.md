# The small open things

What waited for weeks, finished for 0.27. The task: [next/tidy.md](next/tidy.md).

## A press by mistake

**Restart match** and **Restart mission** on the pause page ask first when the match is older than two minutes: "This match ends", a red key and a golden BACK. Below stands whether the match is saved. Esc closes only the question. A young match begins anew at once, as before.

| | What happens |
| --- | --- |
| A match against computers, a mission | It asks. The old match was saved by itself before too, and still is |
| A sharp battle | The key on the pause page asks, and says that this one is not saved. The quick key in the battle does not ask: who presses it wants to be rid of the try, and it lasts minutes |
| With friends | There is no such key. "Give up" of a round, which ends it for all, asked already. Who leaves has his save, a computer leads his army, and he can come back. So nothing changed, except that Esc closes the question there too |

`game/EndQuestion.cs`. Tested in the part `saves`.

## The end of a war

Three points, all in [whole-war.md](whole-war.md#played-by-hand-by-somebody-who-did-not-know-it).

## What nobody uses

```sh
python3 tools/unused.py            # everything, with sizes: what nobody names, and what is in doubt
python3 tools/unused.py sounds     # models sounds other tables code texts design
python3 tools/unused.py --check    # a line for each kind, exit 1 when something is not named by anybody
```

It takes about a minute. A thing is used when the code, a table, a scene, a map or a test names it, also when the name is put together: `$"{style}-ruin"` counts for `ash-ruin` because `ash` is a known word. The names in the packed maps are read too. What only a tool names is in doubt. `KEPT` at the top of the script has what looks unused and is not, with the reason.

| Went | How much | Why |
| --- | ---: | --- |
| Model `pontoon` | 0.8 MB | The floats of a rig are boxes that `Pontoons.cs` draws. The source stays in `tools` |
| Sounds `surge`, `drown0` to `drown2` | 0.3 MB in the game | They had a row and nobody asked for them. They lie in `tools/sounds/unused`, because a tool makes other sounds out of them |
| 15 pieces of code | 40 lines | Declared once and named nowhere else |
| 12 places in missions | | A name with a spot on the map, and no order goes there |
| 208 pictures in `design/shots` | 46 MB | Below |

| Stayed | Why |
| --- | --- |
| `north-bank`, `desert-bank`, `coral-bank`, `ash-bank`, `yard-bank` | On no map, but `tools/maps/forts.py` can put them into a fort when somebody makes one anew. 0.2 MB |
| `menu/campaign-xii` | In doubt: no page shows it, and `tools/menu_art.sh` makes it together with five that are shown. 0.2 MB |
| Places `north-gate` and `tents`, the column `gender` | In doubt: a tool has the same word |
| The tables directly in `data/` | They are the reference for people: `tools/check.py` compares them with the game |
| Texts | `tools/check.py` looked for unused ones already, and there are none |
| Speech | `tools/languages.py voices` looks at each line, and there is nothing too much |

What the script cannot see: a name that is read from a file of the player, and a method that two unused methods call from each other.

## Pictures that no page shows

249 pictures in `design` and `docs` were named by no text. Each was looked at on a sheet of small ones: all are pictures of a step of the work, made for a pull request.

- **208 went:** [the list, with where each came from](tidy-pictures.md). They stay in the history, and pull requests link them by the hash of a commit, so those links still work.
- **11 were in doubt** (2 MB): their name is also a word in a tool or a page, such as `veterans` or `hackers`. They went for 0.31, because no page shows them and they are of an old version. What every other picture is and how it is taken: [shots.md](shots.md).
- **27 in `docs/ui-review` stay:** a page links the whole folder.
- **3 stay for a reason of their own:** `design/art/battle-flood.jpg` belongs to the two that set the look, `trailer-still.jpg` is the title of the trailer, and `39-battle.jpg` is linked in a pull request by the name of a branch.

A clone gets no smaller by this, because the history keeps them. The folder of the work does.

## The size of the game

The ten largest things and what each would save: [download.md](download.md#the-ten-largest-things-027). In short: the film behind the first screen has 86 MB, and a smaller one would save 26 to 48.

**Two packages for the Mac.** 750 MB for Apple processors and 754 for Intel, about 60 less than both in one. The owner's M1 Pro takes `mac-apple`. `tools/release.sh` makes and sends both, and stops when `game/export_presets.cfg` has another version than the game: each Mac has its number twice.

## The disk of the tests

- `tools/parts.py` keeps the pictures of a part that failed. Those of the others go when the part is over, `--pictures` keeps them (4 GB for a full test). `tools/test_all.sh FOLDER --pictures` hands it on.
- **A full disk says so:** `DISK FULL signs: its report or its files could not be written, so it says nothing about the game`, and at the end which parts have to run once more. It still counts as not ready. Tried with a disk of 3 MB.

## Not proven

- Nobody has started one of the two Mac packages on a Mac.
- No person has seen the fall of the leader and the last page in a war of their own, and nobody has heard them. The pictures here come from a match that a tool prepared.
- On a computer without a graphics card the time of the explosions could not be measured as a player has it.
