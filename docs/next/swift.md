# Brief: all this detail, and quicker than before

Read [rules.md](rules.md) first, then [../speed.md](../speed.md) from the first to the last line, [../smooth.md](../smooth.md), [../light.md](../light.md), [../ground.md](../ground.md), [../long-run.md](../long-run.md) (Where the time of a picture goes; F3 to F5). Six threads put detail into the game at this moment. Your task is that the owner's Mac with M1 Pro (17 GB, his own screen and one with 3840 x 2160) gets **quicker, not slower**: High at 1440 lines took 28 ms there; the goal is below 17. Nobody here has such a card, so count, measure with the software renderer in pairs, and know the way an Apple card works: tiles, hidden things sorted out for free where nothing is transparent or thrown away, bandwidth is dear, points are dear, triangles are cheap.

1. **A table of what a picture costs now,** 0.28 against the newest shared branch: looks for each point of the screen, points drawn more than once, layers of transparency, triangles, drawings, bytes read, memory on the card, ms of the program. For a calm base, a battle of 300, a storm at night, a village; High, Medium, Low. A tool that prints it in about a minute, so that each update can be compared. What got dearer goes back to the thread that made it, with a number.
2. **F3, shade that is kept:** what stands still throws its shade into a picture that stays until something near it changes; only what moves is drawn each time.
3. **F4, what is hidden is not drawn:** behind cliffs and hills, under panels and clouds, below the fog of war; far things as simple shapes or pictures of themselves (trees, houses, hedges).
4. **What throws points away** (leaves, grass, fences) costs an Apple card its best trick: fewer of them near, solid shapes far.
5. **F5, a smaller picture and a sharper result:** the way over several pictures needs to know how rotors, turrets, soldiers and the sea moved; try it where the software renderer can prove that nothing smears. Off by default until the Mac has shown it.
6. **No freezes:** no program is made in the middle of a battle, nothing large is loaded there; the test for this stays green with everything new.

Every step: the same picture before and after (difference in numbers), no loss that a judge sees at High. Low must stay as fast as it is. Write plainly what only the Mac can prove, and prepare one command for the owner that measures it in less than five minutes and says the result in three lines.

**First sign of life:** the table of point 1. Tell the coordinating session the hash. The page of this work is `docs/speed.md`, with the old parts shortened.
