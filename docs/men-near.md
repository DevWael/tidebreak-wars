# Soldiers who hold a look from near

The brief is [next/men-near.md](next/men-near.md). What soldiers do and how they move stands in [soldiers.md](soldiers.md); this page is about their bodies, and about knowing them from above.

![Before and now: Riflemen, Conscripts, Engineers and the Longshot, from near and from 205 m](long-run/men-near-first.jpg)

## How it works

- **A finest shape for the nearest twenty** (`nearer` in `tools/soldiers/recruit.py`, `game/UnitModels.Nearest.cs`). When a man is baked, the triangles of his near shape are cut where the dense shape lies away from them, and every corner goes onto the dense shape. So folds, fingers and faces have an outline of their own there. Light and picture stay those of the usual shape, so nothing jumps when it changes. When more than twenty would have it, one has to be nearer.
- **Folds lie where a limb bends** (`pressed` in `body.py`): rings that lean and run into each other at elbow, knee, hip and above the boot. A coat has hanging folds.
- **Bodies:** a thigh that narrows to the knee, a calf, cloth that hangs over the boot, a boot with a waist and a heel, four fingers and a thumb around what he holds, a carved face with twice as many points of the picture.
- **Cloth and steel from very near** take the picture that all vehicles share (`unit_skin.gdshaderinc`).
- **The second man of Riflemen and Conscripts wears the cap of his country** (`tools/soldiers/caps.py`). One who has changed sides keeps the usual one.

## Known from above

![The same battle from 205 m, before and now](long-run/men-near-above.jpg)

- **Riflemen, Engineers, Sappers and the Illusionist keep the colour of their heads** from the usual height (`own_head`): a white helmet, a yellow one, a tall black hat. All others take the colour of the side there, as before.
- **Conscripts, Grenadiers and Sappers have dark trousers and boots, Riflemen light ones** (`dark_below`), so they are told apart when both are on the same side.
- **At 205 m a man is drawn about 1.2 times as tall as he is** (before: 1.15), and the men of a squad stand up to 15 % farther apart there. Both grow slowly from 110 m on. Clicks, hits and rules know nothing of it.
- **The Falconer's bird has short white wings** from above. The Longshot has green sleeves and a pale rifle, and lies down after 1.1 s at rest, not in water.
- **What a man holds is left out last** when `Coarser.cs` makes his shape for far away. Hands of more pieces had pushed the rifles and the crossbows out of it. Head, shins and feet count as much, or he hovers; the test part `warriors` looks after that.

`tools/lineup.sh FOLDER` puts all kinds beside each other at 205 m and cuts them out with numbers. `--near=8` takes each from near.

## What the judges said

![Conscripts, Codebreaker, Falconer, Wind Rider, Longshot and Clay Guard, before and now](long-run/men-near-pairs.jpg)

Judges saw the pictures without knowing which was new.

| From near | Before | Now | Now preferred |
|---|---|---|---|
| First judge, first version, 8 kinds | 4.7 | 5.6 | 8 of 8 |
| Second judge, 26 kinds | 5.8 | 7.4 | 26 of 26 |

| Named from 205 m in battles | Before | Now | Marks for telling apart / looks |
|---|---|---|---|
| Second judge, large signs, growth of 1.35 | 43 of 47 | 40 of 47 | one mark: before 7, now 6 |
| The same judge, other battles, without the large signs | 46 of 48 | 47 of 48 | before 7 / 8, now 8 / 7 |

**The large signs lost and are gone:** wide white wings, a white umbrella, white hats and a growth to 1.35 were taken for each other, glared and hid the men. From above only the four heads, the dark trousers and the bird are left of them.

After that count only `Coarser.cs` changed: crossbows, wings and feet that were missing from above are back. No judge has seen that, but it is what the old look had.

The last count proves no gain in naming: one more of 48 is chance, and by then the judge knew the kinds. The preference is narrow.

## What it costs

- **Processor:** the heavy battle without a picture (about 340 units at the start, mostly squads), 12 runs of each version in changing order: 6.51 ms a frame before, 6.69 ms now. That is 0.18 ms or 2.7 % more, and the uncertainty is as large (0.18 ms). An earlier version was a little faster than before, six runs in between a little slower. So the limit of 3 % is not broken as far as one can see here, but not proven either.
- **Graphics card:** not measured, there is none here. From the usual height a man has the 260 triangles he had. From near the finest shape has about 9 000 triangles instead of 3 000 to 4 500, for twenty men at most.
- **`Budget.cs` holds.**
- **Download:** the shapes of the soldiers take 5.3 MB more, their pictures the same as before. The limit was 15 MB.

## Decisions

- **Only the nearest twenty have the finest shape.** The step before it begins sooner than before.
- **Ten caps and not ten uniforms.** The cap is on the second man of a squad of Riflemen or Conscripts; coat and trousers have the cloth of the country as before. The special warriors of a country keep what they had.
- **No signs over heads.** The brief wants the man himself to be known.

## Still open

- An empty hand closes into a loop: it has the shape of a hand that holds something.
- When a man sits, his coat lies flat like a mat and the thighs of the Missile Team break into flat pieces.
- The faces of the Illusionist and the Sand Conjurer are very dark in the shade of their hats.
- From above Understudy, Hacker and Mesmer are still mixed up now and then: all three show a disc.
- No judge has compared the Clay Guard from near, and none has seen how the men move.
- How they look beside doors, vehicles and walls while one zooms was not looked at by itself. They are drawn only 5 % taller from above than before.
- The graphics card was not measured: there is none here.
