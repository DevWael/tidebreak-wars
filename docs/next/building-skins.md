# Brief: buildings and defences that hold a look from near

Read [rules.md](rules.md) first, then [../long-run.md](../long-run.md), [../hits-buildings.md](../hits-buildings.md), [../long-run/worst.md](../long-run/worst.md), [../long-run/inspection.md](../long-run/inspection.md), [../speed.md](../speed.md), and what the branch `vehicle-skins` does for vehicles (`docs/vehicle-skins.md` there, once it is written; `docs/long-run/skins-first.jpg`). Take over its way of shared skins and shared signs instead of making a second one.

Buildings get cranes, crews, lamps, snow and smoke from the thread `working-buildings`. What is left is their body: judges write "flat red and grey blocks like painted plastic", "clean", "nothing around its feet".

1. **Walls one believes:** brick, plaster that fell off, poured concrete with the lines of its boards, riveted steel plates, corrugated iron, tiles, wood, copper with its green. Each side of the war has its own: NATO light, smooth, of plates and glass; the Soviet Union heavy, of brick, concrete and cast iron. Each of the ten countries adds a habit of its own (tiles of Istanbul, bricks of Lahore, wood of the north) where the building already differs, not more buildings.
2. **Traces of time and work:** water runs down under gutters and pipes, soot above chimneys, rust at bolts, tyre marks at gates, oil under pumps, patches, moss on the north side near the sea, salt at the foot of what stands in the water.
3. **The feet of a building:** a kerb, a yard of slabs or beaten earth, drains, pipes that go into the ground, barrels, crates, cable drums, a bicycle, a bench, a dog's bowl. Nothing that blocks a way or looks like something one can click.
4. **Doors, windows and roofs:** frames, sills, shutters, depth behind the glass, light that somebody left on; roofs with vents, ladders, tanks, laundry, aerials.
5. **Defences** the same, by worst.md: Extractor Bunker, Skyguard Battery, Flak Tower and what follows. The crew, glass and mouths of the guns belong to `air-sea-guns`.

First Command Bastion and Harbour Command, which every player sees all the time, then the five that are built most (`docs/long-run/built.csv`), then by worst.md.

Rules of this work:

- In Blender by scripts in the way of tools/. Blender's files stay outside of the repository.
- The three steps of damage and what falls when a building is lost must go on working for each building that is touched (parts `buildings`, `breaking`, `wrecks`).
- From 205 m a building is calm, its colour of the side and its kind are known at once. Nothing glitters or crawls.
- `Budget.cs` holds: no more looks for a building than now, triangles within the limits. The download grows by 40 MB at most in all, and the memory of the card by 60 MB at most.
- A fresh judge who does not know which is which must prefer it ([../long-run/judge.md](../long-run/judge.md)). The goal is 8 near and 7 from above. What he does not prefer keeps its old look.

**First sign of life:** Command Bastion and Harbour Command from near in front, from behind and from 205 m, before and now, as `docs/long-run/building-skins-first.jpg`. Tell the coordinating session the hash. The page of this work is `docs/building-skins.md`.
