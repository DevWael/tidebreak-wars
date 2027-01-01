# Where things in the game come from

Everything here may be used in a game that is sold. Add a line for whatever you bring in.

| What | Source | Licence |
| --- | --- | --- |
| Units, buildings, scenery, sea, and the ground materials `rock` and `wet` | The original asset pack of this project, and the scripts in `tools/models` and `tools/blender` (Blender is only the tool: what it makes is ours) | Our own |
| Ground materials `sand`, `mud`, `ripples`, `soil`, `meadow`, `forest`, `desert`, `gravel`, `salt` (coast_sand_02, brown_mud, aerial_beach_01, brown_mud_dry, grass_ground, forest_leaves_02, aerial_sand, coral_mud_01, mud_cracked_dry_03) | [Poly Haven](https://polyhaven.com/textures) | CC0 |
| Ground materials `grass`, `snow`, `ice`, `paving`, `jungle` (Grass004, Snow010A, Ice003, PavingStones070, Ground068) | [ambientCG](https://ambientcg.com) | CC0 |
| Fonts Barlow, Cairo (Arabic, Persian), Sofia Sans (Russian, Ukrainian) and Noto Sans SC, JP and KR (Chinese, Japanese, Korean) | See `game/fonts` | OFL |
| Font PadSigns (signs for the buttons of controllers), drawn for this game with `tools/pad_signs.py` | The letters in the signs come from Barlow | OFL |
| Gulls (`gulls.ogg`) and the launch of the great weapons (`launch_ID0.ogg`) | Our own scripts `tools/sounds/gulls.py` and `tools/sounds/launches.py`. Three launches have finished files of the game under them, which were made for it. No recording of others: [how that was proven](next/own-sounds.md) | Our own; for these three also the terms of OpenAI, as below |
| All other effects, engines and the sea | Made for this game with OpenAI sound generation, or by the scripts in `tools/sounds` | Under the terms of OpenAI for the account that made them; our own |
| Music and voices | See `game/sounds/credits.txt` and [the list for builders](developers.md#sounds) | See there |

`tools/maps/fetch.py` downloads the free materials and `tools/maps/materials.py` packs them.
