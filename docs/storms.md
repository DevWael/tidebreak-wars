# Storms, evenings and nights

The brief: [next/storms.md](next/storms.md). Only for the eye: what weather does to units and to sight is as it was.

![Four places, before and now](long-run/storms-first.jpg)

## What a player sees

- **Sand and snow** fly in low soft banks along the wind, with clear gaps. Over the sea they are a thin veil, so water, foam and shore stay in sight.
- **Rain** comes in gusts and slants. The ground is dark, puddles fill the hollows and show the clouds, shadows of clouds cross the land, and lamps burn behind the windows. There is no grey veil any more, only thin curtains.
- **Evenings** are golden: a strong low sun, long shadows, cool shade.
- **Nights** have a moon that stands lower and shines more, so slopes throw shadows. Forts have torches on their walls, at their gates and on their towers.

![Sand, snow and rain now](long-run/storms-weather.jpg)

![Evening and night of the same places](long-run/storms-hours.jpg)

## How

| What | Where |
| --- | --- |
| Curtains, banks: two looks into the picture of soft lumps, drawn long along the wind. Three looks for the banks of fog before | `driven` in `clouds.gdshaderinc` |
| Which kind of weather has which | `Banks` in `WeatherView.Looks`: up to 1 fog, 2 rain, 3 sand, 4 snow |
| Over the sea a third of it is left | `ground_whole.gdshaderinc`, `water.gdshader` |
| Puddles, wet ground | `ground_whole.gdshaderinc`, after "Weather" |
| Sun and moon | `Terrain.SetHour` |
| Torches | `Battle.Torches.cs`, painted by `NightView` like all lamps |

## Mistakes that are gone

- **Torn window light.** The shader took everything grey on a wall for glass, so grey stone shone too. The picture of roughness knows the panes exactly: only glass, shutters and doors are smooth. Shutters let a little light through, doors at the foot of a house none.
- **Dust as solid clouds on the sea.** Sand and snow used the banks of the unknown land.
- **Black dashes in the rain.** With smooth edges a streak thinner than a point was asked for places outside of itself, where its strength was below 0.
- **White spots on dry land at low sun.** Dry ground hardly mirrors the evening sun now.
- **Hard ends of the beams of lighthouses.** They fade out before their end and lie higher over the ground.
- **Rain nobody could see from above.** A drop should never be thinner than a point of the screen, but the rule reckoned with a number that is below 0 in this engine, so it never worked.
- **Wet grass that burned white.** It mirrored the whole sky where it faced it.

## What it costs

`tools/costs.py` at High, against version 0.32 without these changes. Looks are looks into pictures per point of the screen.

| | Looks | Besides |
| --- | --- | --- |
| Calm day | 18.5, the same | the same |
| Rain by day | 20, 5 % fewer | clear paint 0.33, was 0.25 |
| Sand | 20, 4 % fewer | clear paint 7 % less |
| Snow | 20, 4 % fewer | clear paint 0.27, 10 % more |
| Storm at night | 36, 5 % fewer | clear paint 4 % more, 308 drawings, 3 % more |

So rain and snow ask for a little more see-through paint than before, 0.08 and 0.03 of a screen. It looks into no picture, and the looks that are saved are worth more.

With everything drawn in one round ([speed.md](speed.md)) the picture is the same: six of seven pictures of storm, evening and night were 0.6 to 1.5 of 255 apart, and the seventh caught a flash of lightning. Its saved pictures look too dark, because they lack the curve of the screen.

## What judges said

Two fresh judges, one after the other. Neither knew the game or which picture was which. The goal was storm 7, light 7.5 and clear 7 on every coast.

- **Old against new**, the same places side by side: the new one was better in 7 of 7 sets. The ground was newer there, too.
- The first judge found hard lines of sand and snow, puddles like torn paper, and no rain to be seen from above. After that was repaired, the second found the repaired one better in 4 of 4 sets. He saw the rain a little denser than it is now: half of the streaks went afterwards, to save paint.

| Coast | Storm, first | Storm, now | Light | Clear in storms, now |
| --- | --- | --- | --- | --- |
| Bay | 6 | 6 | 7 | 7 |
| Coral | 5 | 6 | 8 | 6 |
| Ember | 6 | 6 | 7 | 5 |
| Estuary | 7 | 7 | 8 | 6 |
| Fjords | 7 | 7 | 8 | 5 |
| Great Delta | 5 | 6 | 8 | 7 |
| Malacca | 6 | 7 | 8 | 7 |
| Nile Delta | 7 | 8 | 8 | 7 |
| Salt Coast | 6 | 6 | 8 | 7 |
| Storm Coast | 6 | 7 | 8 | 5 |
| Sunken | 7 | 8 | 7 | 8 |
| Wadden Sea | 6 | 7 | 7 | 6 |
| White Sea | 7 | 7 | 8 | 6 |

Storm has its 7 on 8 of 13 coasts and light its 7.5 on 9. In storms, clear has its 7 on 6. The light was judged without noon.

## For later

- **Lightning begins in the empty air**, low over the ground, and its fire burns on open water too (Bay).
- **Dark ground in rain** is murky: Ember, Storm Coast. Lit edges of walls and cliffs would help.
- **Ice, snow and land share one white**: Fjords, White Sea. The ice could be bluer.
- **Water on land stays bright blue in rain**, as if the storm did not touch it.
- **Near views of the Salt Coast** are nearly calm in a sandstorm.
- On the Estuary a grey shade on the snow ends in a rather straight edge beside the units (home). Most likely the shadow of a cloud; not followed up.
- The straight bright edge on the ice of the White Sea is the border of the map. It is meant to be seen.

## What is not as wished

- **Edges of shallow water** (Bay, Nile Delta, Wadden Sea) are soft, but still rather straight. They show where tanks can drive, so they stay.
- **Creeks of the Wadden Sea** look a little more like a barrier in the evening, because the low sun puts their bank in shade. At night and in rain one hardly sees them.
