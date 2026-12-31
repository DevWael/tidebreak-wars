# Hit, nearly gone, lost

How vehicles, soldiers, ships, aircraft and giants look when they are hit, and the fire, smoke, pieces and burnt ground that everything uses. Only for the eye: no rule, save or fingerprint knows of it. Buildings: [hits-buildings.md](hits-buildings.md). How things fall apart: [destruction.md](destruction.md).

## What one sees

| | |
| --- | --- |
| **Fire** | A white heart for a tenth of a second, then yellow and orange folds with a rim of deep red, then black smoke. Flames stand on what burns and lean with the wind. By day the ground beside them is lit too |
| **Smoke** | Folded, lit by the sun. Over a wreck stands a black column for about twenty seconds. In a crowd it is shorter and thinner, and it goes thin in front of whoever lives |
| **Pieces** | Bent plates in the colour of the side, bare plates and beams, besides the turret, the wheels and the hatches of the machine itself |
| **The ground** | Black where it burnt, singed around it |
| **Below 92 % health** | Soot on the hull, more with each hit. It is gone when the unit is repaired. The marks of the side stay readable |
| **Below 72 %** | Thin grey smoke |
| **Below 46 %** | Black smoke and small flames, torn plates |
| **Below 24 %** | It burns from end to end, and something glows in the holes. Large ships and giants burn in several places |
| **What each weapon leaves** | Flames burn on for 2.6 s, lightning crawls over the hull for a second, what a laser hit glows and drips, cold smokes white |
| **A wreck** | Bent, its roof open, burnt out: soot, grey ash and rust |

## How it works

1. **`tools/pictures/fire.py`** works out burning gas in a box, once, on the computer of whoever makes the game, and writes four films of 64 pictures into `game/assets/fire/fire.webp`: two blasts, a flame that goes round for ever, and a puff of smoke. Each point says how hot and how thick the gas is there and how much light reaches it from the right and from above. The colours are made in the game, so all fire burns in the same ones.
2. **`blaze.gdshaderinc`** plays them, for all puffs (`shots.gdshader`, `effect.gdshader`). A blast is one picture now and not eleven, so it costs less than before.
3. **`Effects.Blaze.cs`**: `Blow` a blast, `Flame`, `Lights` on the ground, `Comets` that draw smoke, `CookOff` when the ammunition goes, `Lingers` what a weapon leaves. **`Plumes`**: `Ball`, `Fire`, `Pillar` a column of smoke, `Shards` pieces with a form.
4. **`Battle.Hurt.cs`** says who smokes and burns how much. The soot is made by `unit.gdshader` and `giant.gdshader`; how badly a hull is hit lies between 1 and 2 in the number that is 0 to 1 for a wreck, so there is no new number for the graphics card.
5. **`Breakage.cs`** bends the plates of a lost vehicle and opens its roof.

**To look at it:** `tools/hits.sh FOLDER [SCENE,SCENE]`, 15 scenes with eight pictures each (`game/HitsRow.cs`). `tools/hits_sheet.py OUT.jpg BEFORE,NOW` puts two of them on one sheet.
