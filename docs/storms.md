# Storms, evenings and nights

The brief: [next/storms.md](next/storms.md). Only for the eye: what weather does to units and to sight is as it was.

![Four places, before and now](long-run/storms-first.jpg)

## What a player sees

- **Sand and snow** fly in ribbons along the wind, with clear gaps. Over the sea they are a thin veil, so water, foam and shore stay in sight.
- **Rain** comes in gusts and slants. The ground is dark, puddles fill the hollows and show the clouds, shadows of clouds cross the land, and lamps burn behind the windows. There is no grey veil any more, only thin curtains.
- **Evenings** are golden: a strong low sun, long shadows, cool shade.
- **Nights** have a moon that stands lower and shines more, so slopes throw shadows. Forts have torches on their walls, at their gates and on their towers.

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
