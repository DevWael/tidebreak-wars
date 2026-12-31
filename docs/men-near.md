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

- The head keeps its own colour from the usual height; shoulders, chest and back take the colour of the side. So a white helmet, a yellow one and a hood of leaves are three kinds of men.
- **Engineers of both unions have a yellow helmet.**
- All men are drawn 8 % taller from the usual height than before. Clicks and rules know nothing of it.

`tools/lineup.sh FOLDER` puts all kinds beside each other at 205 m and cuts them out with numbers, for a judge who has to name them.
