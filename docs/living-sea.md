# The living sea

What came after [sea-sky.md](sea-sky.md), for 0.30. All of it is for the eye: where the water stands, who may drive and who drowns is as before.

![Before and after](long-run/sea-first.jpg)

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
