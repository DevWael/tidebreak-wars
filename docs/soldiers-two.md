# Soldiers with a weight, and small ones that one finds

Jobs 1 and 2 of [the second inspection](long-run/second.md). Everything here is for the eye: speed, ways, sight and damage are those of before. What soldiers do otherwise stands in [soldiers.md](soldiers.md) and [men-near.md](men-near.md).

![Conscripts and Riflemen, before and now](long-run/soldiers-two-first.jpg)

## How they start, turn and stop

| When | What one sees | Where |
| --- | --- | --- |
| The first 0.55 s | He throws himself ahead, bent low, with long pushes of the back leg (`off`) | `sets_off` in `tools/soldiers/moves.py` |
| On the way | The more he carries, the deeper he bends and sinks with each step (`load` of each style, 0 to 1). Arms, tubes, shields and packs swing, and packs come down a little after him | `goes`, `bounces` |
| In a turn | He leans into it, by up to 22 degrees, and his outer boot throws up dust | `Tips` in `game/UnitModels.Strides.cs` |
| The last 0.95 s | One heel digs in, he sits back against his weight, what he carries pulls him over, and the other foot comes up (`halt`) | `halts`, `Halts` |

- **The lean is a spring,** so it goes too far and comes back. He is drawn slanted and not turned, so his soles stay flat on the ground.
- **Cloth stays behind.** `soldier.gdshader` sees from the slant how he leans, and lets coats and capes fly to the other side. The graphics card gets no new number.
- **In the last step the game and the movement count the same way:** the man comes 0.42 m of his own size, and the foot that stands goes back as fast. `HALTS` and `HALTED` in `moves.py` and `HaltsIn` and `Halted` in `UnitModels.Strides.cs` have to be the same.
- **A single man is drawn up to half a metre behind the place where the rules have him** while he walks. Otherwise he would start and stop from one picture to the next.
- **Understudy and Rusalka** swing both arms. The hand at hat and forehead is gone.
- **The Wind Rider** is left out: it is job 3.

## Dust and prints

- **On grass there were no prints at all** and its dust had the dark green of the grass, so nobody could see it. Now boots press prints into grass for 9 s, and the dust is that of the earth between the blades.
- **A boot that pushes throws dust and clods back,** the last step shoves them ahead, and a plain step leaves a small puff.
- All of it only near the camera, as before.

## Known from above

One broad sign for each kind, flat above him or as light on the ground (`game/above.gdshader`, `game/UnitModels.Above.cs`). It grows out of nothing between 120 and 185 m, so from near nothing has changed. All signs together are one drawing of two triangles each. The shader stands in the list of `Ahead.Shaders.cs`, so it is made beside the menu.

| Who | What |
| --- | --- |
| Illusionist | Three lights of a stage wander over the ground: blue, pink, yellow |
| Hacker | A green beam looks around on the ground |
| Codebreaker | Yellow waves run out over the ground |
| Mesmer | A red and white spiral that turns, with a rim of his side |
| Falconer | A falcon with the wing tips of her side circles over her |
| Longshot | A cloak of leaves with a round mark of his side |
| Summit Guard | A long roll of his side across the pack |
| Blade Dancer | A cape of his side that is spread behind him |
| Conscripts | A star on a round helmet |
| Fledgling | Wings of gold |
| Grenadiers | No new sign: their red rockets are drawn twice as large from there |

