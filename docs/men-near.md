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

- **The head keeps its own colour** from the usual height; shoulders, chest and back take the colour of the side. So a white helmet, a yellow one and a hood of leaves are three kinds of men.
- **One large part for each kind**, light or dark and nothing that glows: yellow helmets for Engineers and Sappers, white wings on the Falconer, a bright umbrella, black wedges in the robe of the Mesmer, a long pale rifle and green sleeves for the Longshot, a large light shield. What was once all in the colour of the side and is no sign of it (the shield, the umbrella) is now light.
- **Conscripts, Grenadiers and Sappers have dark trousers and boots, Riflemen light ones** (`dark_below`), so they are told apart when both are on the same side.
- **At 205 m a man is drawn about 1.35 times as tall as he is.** This grows slowly from 110 m on, and the men of a squad stand up to 35 % farther apart there, so that they do not melt together. Clicks, hits and rules know nothing of it.
- **A Longshot lies down after 1.1 s at rest**, not in water. A man who lies is a long line, and nobody else is one.

`tools/lineup.sh FOLDER` puts all kinds beside each other at 205 m and cuts them out with numbers, for a judge who has to name them. `--near=8` takes each from near.

## Decisions

- **Only the nearest twenty have the finest shape**, as the brief says. The step before it begins sooner than before (170 m and not 260 m), which pays for it.
- **Ten caps and not ten uniforms.** The cap is on the second man of a squad of Riflemen or Conscripts; coat and trousers have the cloth of the country as before. The special warriors of a country keep what they had.
- **No signs over heads.** They were known at once, but the brief wants the man himself to be known.
