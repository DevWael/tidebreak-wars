# Hit, nearly gone, lost

How vehicles, soldiers, ships, aircraft and giants look when they are hit, and the fire, smoke, pieces and burnt ground that everything uses. Only for the eye: no rule, save or fingerprint knows of it. Buildings: [hits-buildings.md](hits-buildings.md). How things fall apart: [destruction.md](destruction.md).

![Before and now](../design/shots/hits-units-round-5.jpg)

## What one sees

| | |
| --- | --- |
| **Fire** | A white heart for a tenth of a second, then yellow and orange folds that rise, then brown smoke. Flames stand on what burns, go with it when it moves, and lean with the wind. By day the ground beside them is lit too |
| **Blasts** | No two are alike: most rise, some roll away to one side, some shoot up in a jet that leans. Size and pace differ. In a great battle they are smaller and leave less smoke |
| **Smoke** | One column, narrow and black below, wide and grey above. In a crowd it is shorter and thinner, and it goes thin in front of whoever lives |
| **Pieces** | Bent plates in the colour of the side, bare plates and beams, besides the turret, the wheels and the hatches of the machine itself |
| **The ground** | Black where it burnt, singed around it, embers in the middle for some seconds. From the usual height it is lighter, so that who fights on it stands out |
| **A hit** | A white flash as wide as the hull, sparks, pale dust around the tracks, and the hull rocks. The heavier the gun the larger all of it |
| **Below 92 % health** | Soot on the hull, more with each hit. It is gone when the unit is repaired. The marks of the side stay readable |
| **Below 72 %** | Thin grey smoke |
| **Below 46 %** | More smoke and small flames, torn plates |
| **Below 24 %** | Black smoke, it burns from end to end and stands crooked. Large ships and giants burn in several places |
| **From high up** | Flames and smoke of a damaged unit stand at the edge of its stern, so that its roof and the colour of its side stay free: [apart.md](apart.md) |
| **What each weapon leaves** | Flames burn on for 2.6 s, lightning crawls over the hull for a second, what a laser hit glows and drips, cold smokes white |
| **A wreck** | Bent, its roof open, burnt out: soot, grey ash, rust and a rest of its paint. Some burn high, some only smoulder |
| **Soldiers** | A shell throws them high and they turn over, fire leaves a black spot, lightning flickers around them. No blood, and helmets are of steel: in the red of a side they would look like it |
| **Giants** | Shots burst on the skin of a shield, not at the feet behind it. When it is used up it falls down in pieces of light |

## How it works

1. **`tools/pictures/fire.py`** works out burning gas in a box, once, on the computer of whoever makes the game, and writes four films of 64 pictures into `game/assets/fire/fire.webp`: two blasts, a flame that goes round for ever, and a puff of smoke. Each point says how hot and how thick the gas is there and how much light reaches it from the right and from above. The colours are made in the game, so all fire burns in the same ones. **These are four numbers and not colours:** the file and its import must stay lossless, or every flame falls apart into squares.
2. **`blaze.gdshaderinc`** plays them, for all puffs (`shots.gdshader`, `effect.gdshader`, `oil_fire.gdshader`). Smoke that is lighter than about 0.15 counts as dust there and is soft and thin.
3. **`Effects.Blaze.cs`**: `Blow` a blast, `Flame`, `Lights` on the ground, `Comets` that draw smoke, `CookOff` when the ammunition goes, `Lingers` what a weapon leaves, `ManDown`. **`Plumes`**: `Ball`, `Fire`, `Pillar` a column of smoke, `Shards` pieces with a form.
4. **`Battle.Hurt.cs`** says who smokes and burns how much. The soot is made by `unit.gdshader` and `giant.gdshader`; how badly a hull is hit lies between 1 and 2 in the number that is 0 to 1 for a wreck, so there is no new number for the graphics card.
5. **`Breakage.cs`** bends the plates of a lost vehicle and opens its roof. **`UnitModels.Soldiers.cs`** (`Struck`) knows what hit a man, and so how he flies.

**To look at it:** `tools/hits.sh FOLDER [SCENE,SCENE]`, 15 scenes with eight pictures each (`game/HitsRow.cs`). `tools/hits_sheet.py OUT.jpg BEFORE,NOW` puts two of them on one sheet.

## What it costs

The battle of the speed test (`--speedtest --heavy --headless --fixed-fps 30`), 300 units, old and new in turns, three times each, December 31, 2026:

| | Before | Now |
| --- | --- | --- |
| A picture of the game, without the graphics card | 4.94 ms | 4.98 ms (+0.8 %) |
| Layers of transparency over the picture | 0.302 | 0.309 (+2.4 %) |
| Puffs that cover | 1,005 | 1,011 |
| Puffs that shine | 501 | 568 (+13 %) |

One run differs from the next by up to 15 % in layers, so these differences are not larger than luck. The film of fire takes about 21 MB on the graphics card. Packed it took 5, but then every flame showed squares. **Not measured:** the time of a real graphics card, and the picture of the renderer for old computers.

## Marks

Before each round somebody who knows the best games of the kind looked at all pictures, each time somebody new, who was not told what had changed. From 1 to 10; half a mark is no difference.

| | Before | 1 | 2 | 3 | 4 | 5 |
| --- | --- | --- | --- | --- | --- | --- |
| Do I see who is hit? | 6 | 6 | 6 | 6 | 6 | 6 |
| Do I feel how hard? | 5 | 5 | 5.5 | 5.5 | 6 | 5.5 |
| Do I see how much is left? | 4 | 6 | 6.5 | 5.5 | 7 | 7 |
| Is fire fire, and smoke smoke? | 6 | 6 | 7 | 6.5 | 7 | 6.5 |
| Is the loss a moment? | 6 | 7 | 7.5 | 7.5 | 7 | 7 |
| What stays? | 5 | 6 | 6.5 | 6.5 | 7 | 7 |
| Can I find my units? | 7 | 6 | 6.5 | 6.5 | 6 | 6.5 |

After the fifth round two mistakes were put right that no judge has seen since: an airship that was burnt fell clean, and its smoke hung in the air in dots.

**Not reached:** no question got the 8 that was the aim. The marks say that hits themselves and finding one's units are no better than before. The pictures of the rounds mostly miss the moment of a hit, which is over in a third of a second. Still open: a heavy tank rocks only a little, soldiers stay small, single units melt together in a crowd, and the hulls of sinking ships are plain boxes from below. No picture shows how a giant is lost.
