# Soldiers with a weight, and small ones that one finds

Jobs 1 and 2 of [the second inspection](long-run/second.md). Everything here is for the eye: speed, ways, sight and damage are those of before. What soldiers do otherwise stands in [soldiers.md](soldiers.md) and [men-near.md](men-near.md).

![Conscripts and Riflemen, before and now](long-run/soldiers-two-first.jpg)

## How they start, turn and stop

| When | What one sees | Where |
| --- | --- | --- |
| The first 0.2 to 0.8 s of a long way | He throws himself ahead, with long pushes of the back leg (`off`) | `sets_off` in `tools/soldiers/moves.py` |
| On the way | The more he carries, the deeper he bends and sinks with each step (`load` of each style, 0 to 1). Arms, tubes, shields and packs swing, and packs come down a little after him | `goes`, `bounces` |
| In a turn | He leans into it, by up to 24 degrees with his legs and less above the belt, and his outer boot throws up dust | `Tips` in `game/UnitModels.Strides.cs` |
| The last 0.95 s | One heel digs in, he sits back against his weight, what he carries pulls him over, and the other foot comes up (`halt`) | `halts`, `Halts` |

- **Each in his own moment.** By his number a man waits up to a quarter of a second, pushes longer or shorter and leans more or less, and begins with the left or the right foot. So it is the same in every match and on every computer.
- **Only a long way makes him duck.** Up to about 8 m he simply walks two steps, without a push and without the deep last step. It grows up to 40 m. Under fire everybody pushes as hard as he can (not looked at by itself). How far the units of others go is not told to a player, so they push as for a long way (`Leaves`, `WayAhead`).
- **The lean is a spring,** so it goes too far and comes back. He is drawn slanted and not turned, so his soles stay flat on the ground.
- **Cloth stays behind.** `soldier.gdshader` sees from the slant how he leans, and lets coats and capes fly to the other side. The graphics card gets no new number.
- **In the last step the game and the movement count the same way:** the man comes 0.42 m of his own size, and the foot that stands goes back as fast. `HALTS` and `HALTED` in `moves.py` and `HaltsIn` and `Halted` in `UnitModels.Strides.cs` have to be the same.
- **A single man is drawn up to half a metre behind the place where the rules have him** while he walks. Otherwise he would start and stop from one picture to the next.
- **Understudy and Rusalka** swing both arms. The hand at hat and forehead is gone.
- **The Wind Rider** is left out: it is job 3.

## Dust and prints

- **On grass there were no prints at all** and its dust had the dark green of the grass, so nobody could see it. Now boots press prints into grass for 9 s, and the dust is that of the earth between the blades.
- **A road under snow** takes prints like snow.
- **A boot that pushes throws dust and clods back,** the last step shoves them ahead, and a plain step leaves a small puff.
- All of it only near the camera, as before.

## Known from above

One broad sign for each kind, flat above him or as light on the ground (`game/above.gdshader`, `game/UnitModels.Above.cs`). It grows out of nothing between 120 and 185 m, so from near nothing has changed. All signs together are one drawing of two triangles each. The shader stands in the list of `Ahead.Shaders.cs`, so it is made beside the menu.

| Who | What |
| --- | --- |
| Illusionist | Three beams of a stage wander over the ground around him: blue, pink, yellow |
| Mesmer | A red and white spiral that turns, with a rim of his side |
| Falconer | A falcon with the wing tips of her side circles over her |
| Longshot | A cloak of leaves with a broad band of his side |
| Summit Guard | A long roll of his side across the pack |
| Blade Dancer | A cape of his side that is spread behind him |
| Conscripts | A star on a round helmet |
| Fledgling | Wings of gold |
| Grenadiers | No new sign: their red rockets are drawn twice as large from there |
| Hacker, Codebreaker | No new sign: a judge preferred the Hacker without his green beam on the ground, and saw nothing gained by the waves around the Codebreaker. Both went out again. They keep the dish and the loop that grow from afar |

![From 205 m, true to size and five times larger: before on the left, now on the right](long-run/soldiers-two-above.jpg)

## What goes with them

![Robot dog and paper dragon, before above and now below](long-run/soldiers-two-dog.jpg)

The robot dog of American squads was made of smooth orange blocks that seemed to glow, and the paper dragon of Chinese squads of smooth red and yellow discs. Both are new, with the worn paint, metal and cloth that vehicles have (`game/companion.gdshader`).

- **The dog** (`Companions.Dog.cs`): a case with seams, bolts and air slits, motors at the hips, knees of steel with a piston, feet of rubber, a head of cameras and a drum that feels distances. The paint is darker, worn to the metal, with mud from below. Its knees fold, its body sinks with each step, and it leans into starts and turns. From 90 m on a shape with a third of the corners takes its place.
- **The dragon** (`Companions.Dragon.cs`): painted paper on hoops of bamboo, strips of cloth between them, a head with teeth, horns and a beard.
- **Falcon, balloon and snow** have their shape of before, but bare bronze, cloth and snow instead of one smooth surface. I looked at all three.

## What the judges said

Two judges who knew nothing of the game or of each other. Each got 28 sheets, old and new mixed by chance, without a word which was which: twelve kinds on grass and two on sand. Then 25 pairs from 205 m.

| | First judge, before | first version | Second judge, before | repaired version |
| --- | --- | --- | --- | --- |
| Starts | 4.1 | 6.4 | 3.5 | **6.6** |
| Turns | 4.3 | 6.0 | 3.9 | **6.2** |
| Stops | 3.9 | 6.4 | 3.3 | **7.0** |
| World | 4.1 | 6.4 | 4.1 | **6.2** |
| From above, eleven to fourteen kinds | 4.6 | 5.7 | 4.8 | **5.6** |

- **The goal of 7 is reached for stops only.** The gain is 2.1 to 3.7 for each question of movement, and no kind got a lower mark than before. The goal is also missed from above.
- **On sand** it is best: starts 8, world 8.
- **From above** the second judge preferred the new picture in 15 of 25 pairs, the old one in 2, and saw no difference in 8. Of those, three kinds have no sign of their own and had not changed.
- **Still weak in their eyes:** the Shield Bearer (the shield hides the man), two men of a squad who stand behind each other in the picture, a turn that is milder than start and stop, prints too faint on dark ground, the lights of the Illusionist ("cheap"), the Fledgling (4 and 6).

**After the second judge, seen by no judge:** the waves of the Codebreaker are gone; the star of a Conscript comes down with him when he sits or kneels (it floated above one who sat); the lean at the start is a little less steep; prints are darker, also on a road under snow; coats do not puff up so much when they run; each man sets off in his own moment; few steps are begun without a duck; the robot dog and the dragon.

![Before and now: Grenadiers, Shield Bearer, Understudy](long-run/soldiers-two-heavy.jpg)

## What it costs

- **Processor:** the heavy battle without a picture (342 squads, `--speedtest --heavy --headless`), old and new in turns, eight times each: 2.9 % more per pair (error 1.0), the middle goes from 7.12 to 7.42 ms (+4.2 %). Allowed are 5 %. The new state has the newest shared branch in it, the old one not. The first version cost 4.8 %: each man had asked for his sign by name in each picture.
- **Graphics card, counted:** the battle of 300, the state before this work against the final one: looks +0.1 %, triangles +0.2 %, the same number of drawings, on High and on Low. The dog and the dragon are not in that battle; near the camera a dog has 2,600 triangles, one for about four squads.
- **No new shader in a battle:** `above` stands in the list that is made beside the menu. That no program is made in the middle of a battle was not measured by itself.
- **Low:** the same movements and signs, dust as the Effects setting allows.

## Not proven

- No real graphics card was there, and nobody has played with it.
- **Movement** of 12 of 26 kinds was judged. The others I have seen myself: Sky Trooper, Exo Ranger and Mole leap or dig in the test, so their start and stop on foot was hardly seen.
- **At night, in rain and on the other coasts** nobody has looked at the signs. They get darker at night by a fixed amount.
- Each judge looked at pictures, 0.2 s apart. How it feels in motion no one has said.

## Tools

`tools/inspect_rows.py` has `--moves` (without the pictures at rest, half the time) and `--ground=sand` or `snow`. `tools/strips.sh` has `--way=CELLS`: how far they walk. Its log says what each man does in each picture.
