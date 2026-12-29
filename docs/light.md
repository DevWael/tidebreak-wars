# Light: HDR, reflections, ray tracing

December 29, 2026. The owner: "I think we should think about hdr and ray tracing." This page says what is in the game now, what was tried and went out again, and what nobody has seen yet.

![Left without HDR, in the middle with it, right only what is brighter than white](../design/shots/light-hdr.jpg)

## HDR

A MacBook with M1 Pro can show light that is several times brighter than white paper. With HDR the battle uses that: sun on the waves, muzzle flashes, explosions, lightning, lava, beams, gold, lamps and windows at night. Ground, sea, units and panels stay as they are.

**Settings, Graphics, HDR: Off or On.** The line is there only where the system says that the screen can do it (macOS with Metal, Windows with d3d12, Linux only under Wayland). Off is the first choice, and no preset changes it.

### How it works

| Part | What it does | Where |
| --- | --- | --- |
| Asking the screen | `Window.HdrOutputRequested`. On a plain screen the window falls back by itself and comes back by itself | `game/Hdr.cs` |
| The curve | ACES ends at white, so with HDR it is AgX with exposure 1.3, contrast 1.65 and 0.9 of the colour. These three were found by laying both curves over the light of the twelve moments, for screens with 1 to 8 times white. One set fits all of them | `Hdr.Dress` |
| What shines | Fire, lamps and beams get more light, and only their hottest part, so fire stays orange. A spark of the sun gets a hot heart and no larger size. How much depends on the room that the screen has above white now | `bright.gdshaderinc` |
| Panels | With HDR the engine mixes light and not the numbers of the screen, so dark glass turned grey and see-through. One paint for all flat things works out another share for each point | `panel_light.gdshader`, `flat_light.gdshaderinc` |
| Pictures for others | Photos, the small picture of a save and the picture of the screen (P) have the plain curve or are turned into 8 bits | `Hdr.PlainOf`, `Hdr.Plain` |
| Tools | Everything that starts with words of its own (trailer, tests, pictures) draws without HDR, whatever the player chose | `Hdr.Apply` |

A new flat shader that writes colours as numbers of the screen ends with `as_shown(...)`, and gets its colours with `Hdr.Numbers`. Without that it is too pale with HDR.

### Measured

This machine has no such screen. `tools/bright_engine.py` makes a copy of Godot that believes that its screen can go to 4 times white. The engine then works out the same picture as for such a screen, and `tools/light.py` reads the light out of it.

MEASURES

