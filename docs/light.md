# Light: HDR, reflections, a sharper picture, ray tracing

December 29, 2026. The owner: "I think we should think about hdr and ray tracing." This page says what is in the game now, what was tried and went out again, and what nobody has seen yet.

![Left without HDR, in the middle with it, right only what is brighter than white](../design/shots/light-hdr.jpg)

The two pictures side by side are from two states of the game: the newer one shows fewer bars of health. That is not HDR.

## HDR

A MacBook with M1 Pro can show light that is several times brighter than white paper. With HDR the battle uses that: sun on the waves, muzzle flashes, explosions, lightning, lava, beams, gold, lamps and windows at night. Ground, sea, paint and panels stay as they are.

**Settings, Graphics, HDR: Off or On.** The line is there only where the system says that the screen can do it (macOS with Metal, Windows with d3d12, Linux only under Wayland). Off is the first choice, and no preset changes it.

### How it works

| Part | What it does | Where |
| --- | --- | --- |
| Asking the screen | `Window.HdrOutputRequested`. On a plain screen the window falls back by itself and comes back by itself | `game/Hdr.cs` |
| The curve | ACES ends at white, so with HDR it is AgX with exposure 1.3, contrast 1.65 and 0.9 of the colour. These three were found by laying both curves over the light of the twelve moments, for screens with 1 to 8 times white. One set fits all of them | `Hdr.Dress` |
| What shines | Fire, lamps and beams get more light, and only their hottest part, so fire stays orange. A spark of the sun gets a hot heart and no larger size. How much depends on the room that the screen has above white now | `bright.gdshaderinc` |
| Panels | With HDR the engine mixes light and not the numbers of the screen, so dark glass turned grey and see-through. One paint for all flat things works out another share for each point | `panel_light.gdshader`, `flat_light.gdshaderinc` |
| Paint and sand | They end at white. After the picture is drawn and before the glow, one step on the graphics card holds everything back that has less than 3.2 times the light of white: a sunny roof, sand, snow. At night, without sun, paint is dark and lamps are weak, so there it is 1.3. What has more is fire, a lamp or a mirror of the sun, and goes through | `PaperWhite.cs`, `paper_white.glsl` |
| A plain screen | The setting rests: the curve is the old one again and nothing is held back, so the picture is the one of Off. On stays chosen, and the line says *Not on this screen* | `Hdr.Shines` |
| Pictures for others | Photos, the small picture of a save and the picture of the screen (P) have the plain curve and no extra light, or are turned into 8 bits | `Hdr.PlainOf`, `Hdr.Plain` |
| Tools | Everything that starts with words of its own (trailer, tests, pictures) draws without HDR, whatever the player chose | `Hdr.Apply` |

A new flat shader that writes colours as numbers of the screen ends with `as_shown(...)`, and gets its colours with `Hdr.Numbers`. Without that it is too pale with HDR.

### Measured

This machine has no such screen. `tools/bright_engine.py` makes a copy of Godot that believes that its screen can go to 4 times white. The engine then works out the same picture as for such a screen, and `tools/light.py` reads the light out of it.

**How much of the picture is above white**, in parts of the twelve moments, for a screen with four times white. *Before* is the first try, *now* is with the step for paint and sand.

| What | Before | Now | Brightest point now (white is 1) |
| --- | --- | --- | --- |
| Sand, desert | 3.84 % | 0.00 % | 1.1 |
| Snow, winter | 0.09 % | 0 | 0.85 |
| Hulls in the sun | 11.54 % | 0.04 % | 3.1 (a few edges of metal) |
| White and mint roofs, sea | 15.57 % | 0.01 % | 1.05 |
| Sun on the water | 1.81 % | 0.31 % | 3.0 |
| Lightning, another stroke each time | 4.35 % | 1.6 to 2.4 % | 4.0 |
| Beams at sea | 1.63 % | 0.47 % | 4.3 |
| Fire and explosions | 10.2 % | 4.6 % | 3.7 |
| Lamps of a giant | 2.49 % | 0.46 % | 3.1 |
| A fight at night | 0.91 % | 0.46 % | 3.5 |
| Molten metal in a base at night | not measured | 7.5 % | 3.4 |
| Lamps and windows of a base at night | not measured | 0.3 % | 3.3 |
| Lit windows of a village at night | not measured | 0.3 % | 1.9 |

A whole picture has 0.01 to 0.07 % above white (six of the twelve moments), before it was up to 3.43 %.

**Other numbers**

| Question | Answer |
| --- | --- |
| Middle tones, HDR beside Off | 2 to 5 of 255 apart, chance in the fight included. Winter is a little lighter: +4 |
| Panels, words and faces | On more than 20 pages 1 to 2 of 255 apart, faces and moving portraits up to 4, none above white |
| Photos and the small picture of a save | The same as with Off |
| Off beside the version before | Outside the fight every point is the same. In the fight smoke, wrecks and waves fall by chance, and the version before differs from itself in the same way |
| New shaders when it is turned on | 5 small flat ones, 2 when the menu made them ready, and none the second time. No shader of the battle |
| Moving to a plain screen and back | No new shader, 0 to 0.2 ms |
| Turning the switch | 10 to 32 ms on this machine, once |

**A fresh judge** saw seven pairs without knowing which is which. In desert, high and sea HDR was preferred, in winter Off, because the snow had more detail; the other three were equal. The judge also found white and mint paint that still shone. After that the limit for paint went from 2.0 to 3.2 by day and to 1.3 at night, and the table shows the numbers after it. The judge did not see the pictures again.

## Reflections: tried, and out again

Tried: calm water that shows giants, ships and forts, made from the picture that is already there, only at the highest quality.

![The sea without it, the first try, the second try](../design/shots/light-mirror.jpg)

It went out for one reason: it does not look better. The camera looks down steeply, so water mirrors mostly the sky, and a ship shows only a small strip of its side. The first try gave a thin rim of dots. The second gave more, but it looked like torn rags beside the hull, because the picture has no light for the sides that the camera does not see. A second camera under the water would show them, but it draws the whole world a second time, far more than the 10 % that were allowed. I took it out before any judge saw it, and its time was not measured.

## A sharper picture for the same work: tried, and no

The game draws a smaller picture and enlarges it (*Upscaling*): with MetalfxSpatial on a Mac, with Fsr elsewhere. Both look at one picture only. Godot also has ways that gather points over several pictures: MetalfxTemporal on a Mac and Fsr2 elsewhere. We looked at Fsr2 beside Fsr, and it stays out.

![The full picture, Fsr as now, Fsr2: the rotors fall apart](../design/shots/light-enlarge.jpg)

**Why not:** the rotors of helicopters fall apart into dots, with the camera still and with it moving. Gulls, thin columns of light and thin shots fray too.

| Likeness to the full picture, 1 is the same | Fsr as now, smooth edges 4x | Fsr2, no other smooth edges |
| --- | --- | --- |
| A hundred units on the way, 59 %, camera still / moving | 0.879 / 0.879 | 0.907 / 0.899 |
| Big battle on land, 59 %, still / moving | 0.881 / 0.880 | 0.910 / 0.889 |
| Battle at the coast, 59 %, still / moving | 0.870 / 0.870 | 0.888 / 0.884 |
| Big battle on land, 50 %, moving | 0.886 | 0.894 |
| Big battle on land, 67 %, moving | 0.906 | 0.914 |

So Fsr2 is a little nearer to the full picture on the whole, and less so when the camera moves. It wins on grass, roads and roofs, and loses on what a player looks at. Names and bars over units are the same with both, because they are drawn afterwards at full size.

**What is a fact**

- These ways must know how each point moved since the last picture. Godot knows it for the camera, the ground and whole units: its own picture of the movement shows that.
- Fsr2 brings its own smooth edges, so the usual ones can be off. Godot's own pages call it the slowest way, and say that on a weak graphics card it may cost more than it brings.
- MetalfxTemporal needs Metal, and has a smallest size that the Mac itself must tell.

**What is a guess**

- Why the rotors break: rotors, turrets, wheels and wings turn inside our own shader, by a number that comes with each unit. Godot seems to keep only the old place of a unit and not its old number, so for it a rotor stands still.
- Smoke, shots and light are see-through and seem to have no movement of their own at all.
- MetalfxTemporal would get the same movement from Godot, so it would most likely have the same fault. Nobody has seen it.
- What it costs on an M1 Pro: we found no number. HDR and photos with it were not tried, because it had failed before that.

**Looked at again, December 31, 2026,** because rotors are soft rings now. Fsr2 with two thirds of the lines: 0.925 to 0.890 with the camera still, 0.923 to 0.891 with it moving. Tanks on the move are whole. The rim of a rotor is jagged and wheels are crumbly, which fits the guess above: the engine does not know that they turn. What it would save: [speed.md](speed.md).

![The full picture, as now, gathered over several pictures; the camera moves](../design/shots/light-gather.jpg)

**To look again:** when Godot keeps the old numbers of a unit too, or when rotors turn as parts of their own. Then start the game on the Mac with `-- --enlarge=MetalfxTemporal --set=Smoothing:0` and look at three things:

1. A helicopter in the air, and a tank that turns its turret: are rotor and gun whole?
2. A big fight while the camera moves: do units, shots or gulls pull something behind them?
3. The number of pictures in a second, beside the game as it is now.

The pictures here come from `FPS=60 tools/twelve.sh FOLDER land` with `--frames=24 --pan=100 --enlarge=Fsr2 --scale=0.59 --set=Smoothing:0`. `--vectors` shows the movement that Godot knows.

## Ray tracing

There is no ray tracing in the game. Godot 4.8 has only the lowest layer of it: a program can build the shapes and send rays, but there is no finished light, shadow or mirror to switch on. That layer is made for Vulkan, and we found nothing that says it works with Metal, which is what a Mac uses. The M1 Pro also has no part for it in its chip; the first Mac that has one is the M3. We look again when Godot has finished light with rays that works with Metal, and when the owner or many players have a chip with that part.

## Ten things to look at

Five minutes. Take the MacBook with its own screen and the HP Z32 beside it. Set the brightness of the MacBook to about half, because at full brightness there is less room above white.

1. **Settings, Graphics on the MacBook.** Is there a line *HDR* under *Bloom*? Choose *On*. Does the picture stand still for a moment?
2. **The settings page itself.** Are white words as bright as before, and not brighter?
3. **A battle by day, over land.** Switch between Off and On. Do grass, sand and tanks look the same?
4. **The sea in the sun.** Do the sparks shine? Are they too many or too strong?
5. **A big fight.** Do shots and explosions shine, and is fire still orange and not white?
6. **A battle at night.** Do windows, lamps and beams shine? Is the dark still dark?
7. **Panels over a bright place.** Put the lower panel over sand or snow. Can you read everything?
8. **Move the window to the HP in the middle of a fight.** Is the picture right at once, without a stop? The line now says *Not on this screen*, and *On* is still chosen.
9. **Move it back, then close the lid with the HP connected, and open it again.** Does the light come back each time?
10. **Press P, and take one photo in photo mode.** Do both pictures look normal on the HP and on a phone?

## Not proven

- Nobody has seen this on a real HDR screen. All numbers come from a program that only believes it has one.
- No time on a real graphics card. HDR needs 8 bytes in place of 4 for each point of the window, and one small step for paint and sand.
- The step for paint and sand has never run with Metal, only with Vulkan.
- Moving between two screens was only played through in a test: the room above white went from 4 to 1 and back.
- Streaming with HDR on was not tried. What a stream shows is then up to the streaming program and the system.
- The switch itself takes longer than the 10 ms that were wanted: see the table.
- Lava was not looked at. Its hottest part has 5 times the light of white, so it should shine like fire.
- Pale columns of light over a base stay just below white; only their foot shines.

