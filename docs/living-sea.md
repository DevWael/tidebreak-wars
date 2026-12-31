# The living sea

What came after [sea-sky.md](sea-sky.md), for 0.30. All of it is for the eye: where the water stands, who may drive and who drowns is as before.

![Before and after: day, shore, ships, low water, lagoon, night, dusk](long-run/sea-pairs.jpg)

![The sea rises over a lagoon of Coral Isles](long-run/sea-rising.jpg)

## What one sees

- **Waves of three sizes** lie over each other, each turned a little. From 205 m no pattern comes back that one could see.
- **The swell** comes in long rows, bends around headlands and shines where the light goes through its crests. The valleys between them are dark.
- **Foam** is a sheet, then a sheet with holes, then threads, then nothing. It is pushed to and fro by the waves, thick in the middle and grey on one side. Under it the water is pale from bubbles.
- **Breakers** have a ragged front and leave a field that breaks up. At a rock the water stands up in sheets, leans with the wind and falls back in drops.
- **The shallows glow** down to 1.2 m, and there the glowing ends: exactly where a tank stops. On their floor move real lines of light.
- **Ships** draw two arms and rows of waves behind them. They cross those of other ships. Small boats rock in them, and every hull rides the crests that one sees.
- **Evening and night:** the sun lays a broad road on the sea, the moon a narrow one.

## Where it is

| File | What |
| --- | --- |
| `tools/make_sea.py` | Makes the four pictures `sea_waves`, `sea_crests`, `sea_foam`, `sea_light` in `game/assets/terrain`, in about 15 seconds |
| `game/water.gdshader` | The sea |
| `game/SeaField.cs` | Also knows which way the swell runs at each place |
| `game/surf.gdshader`, `hull_wave.gdshader` | Spray, wakes |
| `game/Sailing.cs` | Hulls in the swell and in the wakes of others |
| `tools/sea.sh`, `game/SeaLook.cs` | Pictures of the sea, always from the same places. With `--serve` a changed shader is seen within seconds |

## Decided

- **One picture holds this moment and the next one.** So a wave that moves costs one look and not two. That paid for the third size of waves.
- **Which way the swell runs is worked out beforehand.** Taken from neighbouring points of the screen it showed as a grid of dots from 60 m.
- **All values of the foam picture are equally frequent.** Half of the foam is then half of the area, and foam can get less without a jump.
- **The colour changes at the depth of the rules,** not at the depth with the waves on it. The first version was more beautiful but hid the edge, and a blind judge told the depth better in the old sea.
- **The waves do not lift the surface.** That stays as in sea-sky.md.
- **The old pictures of waves and foam stay,** because the great wave, the marks on the water and the view from below use them.

## Marks

Two judges who did not know which side was new saw ten pairs each, mixed: Storm Coast by day, in a storm, with ships, at low water and at night, Coral Isles, Northern Fjords at dusk.

| | Before | First judge | Second judge |
| --- | --- | --- | --- |
| The new sea is preferred | | 10 of 10 | 10 of 10 |
| Mark on average | 4.6 and 4.8 | 6.6 | 6.85 |
| Shallow and deep are easier to tell apart, of six pairs | | 1 new, 5 old | 6 new |

After the second judge the edges of foam became softer, the green lanes behind ships went, and the rollers of the rising sea became foam. No blind judge has seen that.

## What it costs

December 31, 2026, no graphics card, four processors, 960 x 540, Storm Coast, old and new in turns, the middle of 16 pictures (of 8 with simple water). The times only say how the two versions relate.

| A whole picture | Before | After |
| --- | --- | --- |
| Nearly only sea | 750 ms | 606 ms (-19%) |
| Shore from 205 m | 656 ms | 566 ms (-14%) |
| Flats at 120 m | 994 ms | 844 ms (-15%) |
| Shore in a storm | 735 ms | 628 ms (-15%) |
| The same four with Water on Simple | 460, 392, 586, 473 ms | 305, 305, 444, 381 ms (-20 to -34%) |
| Looks of the sea for a point, every branch taken | 32 | 31 |
| Working out the swell of Coral Isles, beside the loading | 222 ms | 241 ms |

The new pictures take 5.5 MB in the download and about 13 MB on the graphics card. The sheet of waves behind a ship covers about twice the area of before. The rules are the same, so the time of a tick is too. No new program is made in a battle: all shaders have the names that they had.

## Not reached, not proven

- **8 is not reached.** The best picture has 7.5. What the last judge still dislikes: foam that looks torn, a pale edge at cliffs, breakers at even distances over flats, corals that stand in a block of turquoise.
- **Nothing was seen on a real graphics card,** and nobody has seen the sea move: all was judged by single pictures. Whether something flickers must be looked at on a Mac.
- **Many ships at once** were not measured, nor the time for the rocking of hulls.
- **Not looked at with the new sea:** the held sea, the great wave, sea ice from near, and all coasts but Storm Coast, Coral Isles, Northern Fjords and a part of White Sea. With the simple renderer waves and foam are there, but the deep sea is very dark; whether it was so before was not compared.
- **Not done:** lines where the tide turned, whirls at rocks and piles, oil and pieces after a loss, a better wet edge and streams at low water. What sea-sky.md and under-sea.md made of these is as before.
