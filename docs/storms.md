# Storms, evenings and nights

The brief: [next/storms.md](next/storms.md). Only for the eye: what weather does to units and to sight is as it was.

![Four places, before and now](long-run/storms-first.jpg)

## What a player sees

- **Sand and snow** fly in ribbons along the wind, with clear gaps. Over the sea they are a thin veil, so water, foam and shore stay in sight.
- **Rain** comes in gusts and slants. The ground is dark, puddles fill the hollows and show the clouds, shadows of clouds cross the land, and lamps burn behind the windows. There is no grey veil any more, only thin curtains.
- **Evenings** are golden: a strong low sun, long shadows, cool shade.
- **Nights** have a moon that stands lower and shines more, so slopes throw shadows. Forts have torches on their walls, at their gates and on their towers.

![Sand, snow and rain now](long-run/storms-weather.jpg)

![Evening and night of the same places](long-run/storms-hours.jpg)

## How

| What | Where |
| --- | --- |
| Curtains, ribbons: two looks into the picture of soft lumps, drawn long along the wind. Three looks for the banks of fog before | `driven` in `clouds.gdshaderinc` |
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
- **Wet grass that burned white.** It mirrored the whole sky where it faced it.

## What it costs

`tools/costs.py` at High, against version 0.32 without these changes. Looks are looks into pictures per point of the screen.

| | Looks | Besides |
| --- | --- | --- |
| Calm day | 18.5, the same | the same |
| Rain by day | 21, the same | clear paint 0.27, was 0.25 |
| Sand | 20, 4 % fewer | clear paint 18 % less |
| Snow | 20, 4 % fewer | clear paint 3 % more |
| Storm at night | 37, 2 % fewer | 308 drawings, 3 % more |

## What is not as wished

- **Edges of shallow water** (Bay, Nile Delta, Wadden Sea) are soft, but still rather straight. They show where tanks can drive, so they stay.
- **Creeks of the Wadden Sea** look a little more like a barrier in the evening, because the low sun puts their bank in shade. At night and in rain one hardly sees them.
