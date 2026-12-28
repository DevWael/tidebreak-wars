# Smooth

December 28, 2026. In three days the game got new art everywhere: giants, soldiers, pieces that break, life in the world, sea and sky, shots and hits. This page says what all of it together costs, what was cut, and what was decided on the way. How the speed test works and the older numbers are in [speed.md](speed.md).

## What costs most

Counted, because there is no graphics card here: `--weigh=base,town,fight,war,late,night,storm,giant --map="Storm Coast"` (`game/Weigh.cs`). It puts up the same scenes in every version of the game, at the normal height, with models chosen as for 1440 lines. `--pieces` hides one thing after the other and says what each is worth, `--headless` times the work of the processor without the noise of a renderer.

@@TABLE@@

**The five largest pieces, and what became of them**

1. **Heaps of salvage: 80% of all triangles of an empty base.** All heaps of the whole map were one list with one shape of 2,435 triangles, drawn in every picture and once more in each of the two pictures of the shadows, wherever one looked. Now only those in view are drawn, with 591 triangles from the normal height.
2. **Two pictures of shadows.** The sun drew everything twice, a sharp picture near the camera and a coarse one far away. When the camera looks down as usual, everything is about equally far away: one picture has the same points for each metre. Only the low view has two. (`Terrain.Shade.cs`)
3. **Empty lists.** Each model has a list for each of its four shapes and two for its shadow, some four hundred in all, and each was given to the graphics card also with nobody in it. Now an empty one is hidden. (`Throng.cs`)
4. **Soldiers.** A man is 20 points high from the normal height and had 1,190 triangles, five to a squad. From there he has about 200 now. The shape is made while the game loads (`Coarser.cs`).
5. **The work of the program for a picture**: see below.
