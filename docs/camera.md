# The camera: photos of a match

A photo mode stops a match at its best moment. The camera is free, light and time can be turned, and one key saves the picture.

## For players

| What | How |
| --- | --- |
| In | Ctrl + P (on a Mac Command + P) or F10, the camera in the pause menu, or the camera in the bar of a replay |
| Out | Esc, the same key, or the cross. The view, the hour and the weather are exactly those from before |
| Fly | W A S D or the arrows. E up, Q down. Shift is quick, Alt is slow |
| Look | Hold the right button |
| Go around something | Hold the left button on it |
| Nearer, farther | The wheel, towards the mouse |
| Stand before something | Double click on it |
| What is sharp | Click on it |
| Soldiers | Click on them twice: they look at the camera. Once more: they salute. Once more: they cheer. Once more: they go on |
| A sign | Click opens its slider or its pictures, the wheel over it turns it, a right-click puts it back |
| One second back, a little on | The keys for slower and faster. A pause key runs slow motion |
| Take the photo | Space or Enter. F12 works too |
| Hide the row | It goes by itself. End hides it until End is pressed again |
| Controller | Left stick flies, right stick looks, triggers down and up. A takes the photo, X makes the middle sharp (twice: go there), Y hides the row, LB one second back, RB slow motion, the cross goes along the signs and turns them, B leads back |

The photos are PNG files in the folder `Tidebreak Wars` in the pictures folder of the system. The small copy in the corner leads there. They are as large as the window, or twice as large.

**The signs,** from left to right: back, slow motion, on; lens, blur, tilt; hour, weather, colours; dark edges, cinema bars; size, photo; out.

## Rules that it keeps

- **It never touches the match.** The match waits outside. An earlier moment is a battle of its own, made out of the tape of the match as in a replay, and it is thrown away afterwards. The self-test compares the fingerprint with a match that had no photo mode.
- **It shows nothing that the player does not know.** The fog of war stays, and who is not seen is not there. In a match one can go back 20 seconds and to now, never past it. In a replay the eyes of the replay count.
- **A match over a network** has no photo mode, its replay has: `Battle.CanPhoto` is the one place that says so. The scenes at the start and at the end have none either: they have a camera of their own.

## How it works

| File | What it does |
| --- | --- |
| `game/PhotoMode.cs` | The camera, mouse, keys and controller, the time, the shutter |
| `game/PhotoMode.Signs.cs` | The row of signs, sliders, small pictures, flash and copy |
| `game/Battle.Photo.cs` | What a battle does for it: takes away rings and beams, says what is under the mouse, where the camera has room |
| `game/Main.Photo.cs` | In and out, and other moments |
| `game/Terrain.Photo.cs`, `photo_stars.gdshader`, `photo_moon.gdshader` | Sun, sky, haze, stars and the moon, which goes its way with the hour. The clouds: `tools/make_photo_sky.py` |
| `game/Scenery.Photo.cs` | Trees and houses are as fine through a long lens as if one stood before them |
| `game/PhotoLooks.cs` | The six looks: a cube of 24 x 24 x 24 colours each |
| `game/PhotoFilm.cs`, `photo_frame.gdshader` | A second camera that draws the picture without signs, and the file. Dark edges and bars |
| `game/UnitModels.Photo.cs` | Soldiers who pose |
| `game/PhotoStrip.cs`, `tools/photo.sh` | Photos out of a replay by a list, for builders |

**Going back** needs a second match that has come to that moment. It begins at the newest save that is old enough (`SaveShelf.Before`, which only looks and does not count as going back), so it mostly has to play a few minutes and not the whole match. Without automatic saves it plays all of it, and at a high speed the last save is further away: then "back" stays grey for longer. It starts when the photo mode is opened, beside the drawing: a match that nobody photographs pays nothing. Until it is there the sign for "back" is grey. The last 3 seconds before a moment are played at once, so that smoke hangs in the air.

**Hour and weather** are held for the eye only (`NightView.Held`, `WeatherView.Forced`). The rules know nothing of either.

## Decisions

- **A click on something makes the rest soft at once.** Else the first click would seem to do nothing.
- **Double click instead of a list of views.** It finds a free place near the ground on the side from which one comes.
- **The camera moves by itself nowhere else.** No shake, no drift: a picture is composed.
- **Trees are in the way only with their trunks,** or nobody could fly through a wood.
- **Bars are in the picture** and do not cut it, so every photo of a screen has the same size.
- **The effects and voices are silent,** wind and sea stay. The shutter is the only sound.
- **Close, everything is as fine as it can be,** with its own shadow, whatever the settings say, and there is a little more light from the sky in the shadows by day.

## Pictures

All taken with the mode itself out of replays: [the giant at sunset](../design/shots/camera-giant.jpg), [an attack from the air](../design/shots/camera-airship.jpg), [snow](../design/shots/camera-snow.jpg), [an army on its way](../design/shots/camera-army.jpg), [a giant in the rain](../design/shots/camera-rain.jpg), [a base at night](../design/shots/camera-night.jpg), and [the row of signs](../design/shots/camera-row.jpg).

## What still looks plain from near

- The spruces are smooth cones, one on the other.
- Vehicles on a steep slope can have wheels in the air.
- The units and parts in this list. It is what was seen in some thirty pictures, not a search through all units, so there are fewer than ten and others may be plainer:

| What | What is plain | Seen |
| --- | --- | --- |
| Upgrade Sun Dishes, on every armed vehicle of Egypt | A flat disc of one colour with corners at its rim. It is no part of a vehicle: `game/UpgradeModels.cs` makes it, so one better dish repairs all | from 17 to 60 m |
| Other parts of upgrades: balls, cones, tubes | Made of the same few simple shapes, with corners and without a picture on them | 20 m |
| `bulwark` | The front of the hull is one smooth plate in the colour of the side | 18 m, in snow |
| `thunderhead` | The cab and the box behind it are plain blue surfaces | 24 m |
| `storm-glider` | From below one brown surface | 18 m |
| `zeppelin` | The box under the cabin has nothing on it; the hull is good | 34 and 62 m |
| `splinter` | The sides of the hulls are flat, with stripes only | 20 m |
| `colossus` | A brown patch with corners on the front of the turret | 34 m |

- The first step back in time makes the ground anew, so the picture stands still for a moment.
