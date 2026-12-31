# The living sea

What came after [sea-sky.md](sea-sky.md), for 0.30. All of it is for the eye: where the water stands, who may drive and who drowns is as before.

![Before and after: day, shore, storm, ships, low water, lagoon, night, dusk, the turned tide, the simple renderer, the rising sea](long-run/sea-pairs.jpg)

![The sea rises over a lagoon of Coral Isles](long-run/sea-rising.jpg)

![Before and after from a low camera: morning, day, storm, evening; spray and the pools of Great Delta](long-run/sea-low.jpg)

## What one sees

- **Waves of three sizes** lie over each other, each turned a little. From 205 m no pattern comes back that one could see.
- **The swell** comes in long rows, bends around headlands and shines where the light goes through its crests. The valleys between them are dark.
- **Foam** is a sheet, then a sheet with holes, then threads, then nothing. It is pushed to and fro by the waves, thick in the middle and grey on one side. Under it the water is pale from bubbles.
- **Breakers** have a ragged front and leave a field that breaks up. At a rock the water stands up in sheets, leans with the wind and falls back in drops.
- **The shallows glow** down to 1.2 m, and there the glowing ends: exactly where a tank stops. On their floor move real lines of light.
- **Ships** draw two arms and rows of waves behind them. They cross those of other ships. Small boats rock in them, and every hull rides the crests that one sees.
- **The tide turns:** a crooked line of foam lies off the shore for about a minute. While the tide runs, whirls come up behind narrow rocks, buildings in the sea and ships that lie still. A held sea has none.
- **Low water:** streams run down to the sea, and the tongue of a wave slides back as a thin film.
- **After a loss** planks, boxes and drums swim in and around the oil.
- **Evening and night:** the sun lays a broad road on the sea, the moon a narrow one.

## Where it is

| File | What |
| --- | --- |
| `tools/make_sea.py` | Makes the four pictures `sea_waves`, `sea_crests`, `sea_foam`, `sea_light` in `game/assets/terrain`, in about 15 seconds |
| `game/water.gdshader` | The sea |
| `game/SeaField.cs` | Also knows which way the swell runs at each place |
| `game/surf.gdshader`, `hull_wave.gdshader` | Spray, wakes |
| `game/Sailing.cs` | Hulls in the swell and in the wakes of others |
| `game/WaterMarks.cs`, `water_mark.gdshader` | Oil and what swims in it, rings, boiling water, whirls |
| `tools/sea.sh`, `game/SeaLook.cs` | Pictures of the sea, always from the same places. With `--serve` a changed shader is seen within seconds |

## Decided

- **One picture holds this moment and the next one.** So a wave that moves costs one look and not two. That paid for the third size of waves.
- **Which way the swell runs is worked out beforehand.** Taken from neighbouring points of the screen it showed as a grid of dots from 60 m.
- **All values of the foam picture are equally frequent.** Half of the foam is then half of the area, and foam can get less without a jump.
- **The colour changes at the depth of the rules,** not at the depth with the waves on it. The first version was more beautiful but hid the edge, and a blind judge told the depth better in the old sea.
- **The pictures of waves are kept without loss, also on the graphics card.** Packed, this moment and the next one were damaged in different ways, and the whole sea trembled: more than twice as much as before. `tools/sea.sh` takes directly successive pictures with `NAME*7@`; look at them after every change of the waves.
- **Foam follows only the large waves,** for the same reason.
- **Shadows on the water are half as deep as on land,** because water is lit from inside. They cut foam into blue pieces.
- **Rollers of the rising sea do not lean at a cliff.** There they showed as blue squares of one metre, in the old sea too.
- **Waves come in sets:** some crests break hard, others hardly.
- **From a low camera the sky lies on the water in wide flat pieces.** The true mirror of the clouds drew them upright, as grey blocks, most of all in the mist of the morning. From high above it is still the true mirror.
- **No wave leans away from the eye further than one could see.** The sheet of water is flat, so it showed the hidden side of each wave, as a grey plate with a pale edge. Godot's own reflection of the sky is off for the same reason: the shader makes its own.
- **The edge of the shallows is drawn, not cut.** Maps are made of cells of 2 m, and where the bottom falls like a wall the edge ran straight, in small steps. `SeaField.Shelf` holds the ground as the colour shows it: the edge winds up to 2.5 m out over the deep and about half a cell at most the other way. The self-test looks at every coast, at four heights of the sea: where a tank can go in a cell and in all cells around it, the water never looks too deep. The rules know nothing of it.
- **A wall that stands wholly under water makes no surf,** and over wide flats breakers are weaker.
- **The simple renderer gets lighter water.** Its deep sea was nearly black, before this work too.
- **The waves do not lift the surface.** That stays as in sea-sky.md.
- **The old pictures of waves and foam stay,** because the great wave, the marks on the water and the view from below use them.

## Marks

Two judges who did not know which side was new saw ten pairs each, mixed: Storm Coast by day, in a storm, with ships, at low water and at night, Coral Isles, Northern Fjords at dusk.

| | Before | First judge | Second judge |
| --- | --- | --- | --- |
| The new sea is preferred | | 10 of 10 | 10 of 10 |
| Mark on average | 4.6 and 4.8 | 6.6 | 6.85 |
| Shallow and deep are easier to tell apart, of six pairs | | 1 new, 5 old | 6 new |

After that came everything from the tide to the simple renderer. Two more judges saw twelve pairs, and preferred the new sea in all but one, which was equal. But most of the new pictures were smaller than the old ones, both judges noticed it, and so **their marks do not count**. Their remarks were worked in. A fifth judge then saw thirteen pairs of equal size, with the new state:

| | Before | Fifth judge |
| --- | --- | --- |
| The new sea is preferred | | 13 of 13 |
| Mark on average | 4.4 | 7.0 |
| Best and worst picture | 6 and 2 | 8 (three times) and 5 (simple renderer) |

This judge says that after the first pairs one can tell which version is which, by the waves themselves. So later marks may lean on the earlier ones.

**The round for the low camera.** A sixth judge saw thirteen pairs of equal size, the state before this round against the new one: morning, day, storm and evening from low down, the usual views from above, Great Delta. The new one is preferred in 12, one is equal; 6.4 on average against 4.7. From low down it is 4.5 to 7 now and was 3 to 4. After that the mist of the morning was made thinner, as the judge wished.

## What it costs

December 31, 2026, no graphics card, four processors, 960 x 540, Storm Coast, old and new in turns, the middle of 16 pictures (of 8 with simple water). The times only say how the two versions relate.

| A whole picture | Before | After |
| --- | --- | --- |
| Nearly only sea | 770 ms | 373 ms |
| Shore from 205 m | 673 ms | 394 ms |
| Flats at 120 m | 995 ms | 620 ms |
| Shore in a storm | 731 ms | 465 ms |
| The same four with Water on Simple | 475, 427, 694, 597 ms | 249, 259, 383, 341 ms |
| Twenty ships under way, from 205 m (8 pictures) | 924 ms | about 530 ms |
| Looks of the sea for a point, every branch taken | 32 | 32 |
| Looks of the marks on the water | at most 12 | 10 |
| Working out the swell of Coral Isles, beside the loading | 222 ms | 241 ms, before the streams were added |

**Do not expect half the time on a real card.** With packed pictures the gain was 14 to 19% (20 to 34% with simple water). The rest is there because a processor has to unpack them by itself and a graphics card does not. For a card, pictures that are not packed mean more to read from its memory. The times were taken before the last repairs, which add no look.

The new pictures take 4.7 MB in the download and about 18 MB on the graphics card. The picture of streams and pools takes twice as much as before. The rules are the same, so the time of a tick is too. No new program is made in a battle: all shaders have the names that they had.

How much the sea trembles between directly successive pictures (less is calmer), before and after: 0.69 and 0.65 by day from 205 m, 1.82 and 1.58 from 60 m, 2.40 and 3.20 in a storm.

The round for the low camera was measured by itself, in the same way, old and new in turns (16 pictures each): 460 and 466 ms for open sea, 482 and 490 at the shore, 855 and 867 over flats, 498 and 502 from low down. That was before the soft edge of the shallows, which adds one look and a picture of at most a few MB, worked out beside the loading.

## Not reached, not proven

- **8 on average is not reached,** only in three pictures. What the last judge still dislikes: grey patches of sky with sharp edges on dark water, spray that looks cut out, thin breakers over flats that lead to no shore, a sharp edge of the shallows. That edge is wanted: it is where tanks stop.
- **Nothing was seen on a real graphics card.** The sea was looked at in rows of twelve pictures, half a second apart, by day and in a storm, and while it rises in a row of eight. No jumps were seen. Nobody has seen it move at full speed. A storm is livelier than before.
- **The time for the rocking of hulls, and for finding the rocks for the whirls,** was not measured by itself.
- **Looked at, but by no judge:** the held sea, the great wave, ice, twenty ships, whirls beside a ship, pieces in the oil, streams at low water. Whirls at buildings in the sea were not photographed.
- **From a low camera** white slabs of foam in a storm have no shade, the far sea in the evening is flat and brown, and some spray still looks like splinters. The pools of Great Delta are round now, but still look like stains without a slope.
- **Seen on** Storm Coast, Coral Isles, Northern Fjords, Great Delta, Salt Coast, the Estuary and a part of White Sea only.
