# Brief: foundations for more detail on the M1 Pro

Read [rules.md](rules.md) first, then [../long-run.md](../long-run.md), [../speed.md](../speed.md), [../light.md](../light.md), [../nature.md](../nature.md). The owner wants graphics that impress on a Mac with M1 Pro, above all **the level of detail**. High with 1440 lines took 28 ms there. Points are expensive, triangles are cheap.

You do F1, F2 and F6 of the long run, in this order:

1. **F6, small, first:** the speed test names ms for ground, sea, units, plants, shade, ambient shading, smoke and glow, each with and without, in a table that one can compare between versions, with the version in it. It must not take longer than now. This part should go out with 0.29, so that the owner measures the state before.
2. **F1, ground painted once:** today `ground.gdshader` looks into pictures up to 45 times for each point. Try to put the finished ground (colour, relief, roughness, wet or dry apart, because the sea changes it) into large pictures around the camera, finer near and coarser far, painted when a part comes into view, a few parts for each frame. The sea, tracks, burnt ground and clouds change while one plays: keep them outside or paint only their part anew. Prove first with one coast that the picture is the same (same place, same light, difference picture), then count looks for each point, memory (at most 400 MB more), and what happens when the camera jumps. If it does not pay, say so and show the numbers.
3. **With the room that this gives: ground from near** (D4). Stones, grass, shells, cracks, puddles, foam lines, wet sand that dries. Real relief that takes light. From 15 m it must hold a long look, from 205 m it must stay calm.
4. **F2, light worked out in Blender:** how much sky each place sees and what light comes back from walls, cliffs and roofs, in a coarse grid for each coast, used by ground, buildings, units and plants. Broken buildings must not leave a wrong dark place for long. Show noon, evening and night.

Everything through `--budget`; new looks need their limit there with a reason. Nothing may bring back freezes: no program is made in the middle of a battle ([../smooth.md](../smooth.md)). Low must stay as fast as it is, and High must get faster, not only nicer. Without a graphics card you count; the owner measures. Say clearly which is which.

**First sign of life:** before and after of the ground from 15 m and from 205 m on Storm Coast, as `docs/long-run/ground-first.jpg`. Tell the coordinating session the hash.
