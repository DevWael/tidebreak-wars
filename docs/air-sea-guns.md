# Aircraft, ships and guns that live

What fights in the air, on the sea and from a fixed place looked finished and dead: empty decks, blades that stood still, painted glass, shots out of the wrong place. The brief is [next/air-sea-guns.md](next/air-sea-guns.md), the marks of the judges are in [long-run/worst.md](long-run/worst.md). The rules of the game are the same as before: all of this is only drawn.

![Before and after: Pike, Hammerhead, Refractor, Fort Gun, Lightkeeper, Snare](long-run/guns-first.jpg)

![Refractor, Lens Tower, Skyguard Battery, Flak Tower, Wren, Pike](long-run/guns-now.jpg)

## What one sees

- **Crews.** Sailors look out with glasses, scrub, walk their round and stand beside their guns; gunners stand on towers and at forts. They hide behind nothing and take no orders. Who stands where: `Outfits` in `game/Dressing.Places.cs`.
- **Guns that look around.** One without a target turns somewhere, waits, and turns again. One against aircraft sweeps the sky (`Watches`).
- **Blades** that turn are a blurred disc with a shine in it, and one sees them slow down when the engine stops.
- **Glass** that is cut, not painted: the prism of the Refractor, the lens of the tower, the crystal of salt. The light is followed through the piece itself, so its edges have the colours of the rainbow (`game/glass.gdshader`).
- **Lamps** red to port, green to starboard, white behind, small and sharp.
- **Shots** leave from the tube that one sees, one after the other: `Mouths` in `game/UnitModels.Mouths.cs`. Rockets of an aircraft fly straight ahead and no longer up through the rotor.
- **Ships and water.** Foam lies along each hull. A submarine that dives shows its back and its dark body under the surface; before one saw only a tower and a gun that floated by themselves. The floats of a Snare ride the waves.
- **Weight.** Helicopters lean before they turn and lower the nose before they go.
- **Skin.** `tools/blender/wear.py` puts plates, rivets, rust that runs down, soot at mouths, oil along the wind and bare metal on edges into the baked pictures. One table (`WORN`) says how much each model gets.
- **The Fort Gun** is new: oak with grain, iron bands, ropes, a barrel of bronze.

## How it is made

Everything besides the model hangs on it in one class, `Dressing`: people, blurs, lamps and glass are four crowds (one draw each), so forty ships cost the same number of draws as one. People are the ones of the towns (`LifeModels.Crew.cs`) and are left out from far away. `--bare` starts the game without all of it, to compare and to measure.

A new model: `tools/deck_places.py NAME` prints how high its decks are, `--rotors` where its blades are. Then one line in `Outfits`.

## What a fresh judge says

He saw nine pieces, before and after, mixed and without knowing which is which. He preferred the new one nine times out of nine. All in all, without the picture of the menu: 4.6 before, 5.9 now.

| Piece | Before | Now | What is still the worst |
| --- | --- | --- | --- |
| Snare | 3.5 | 4.0 | its shot showed nothing; after him it got light and boiling water |
| Lens Tower | 4.5 | 5.8 | the beam leaves the rim, not the middle of the lens |
| Lightkeeper | 4.7 | 7.0 | from high up the lamp is lost |
| Flak Tower | 4.7 | 5.7 | small flashes; after him they are twice as large |
| Wren | 3.2 | 5.0 | the fire of the rocket stood upright; repaired after him |
| Refractor | 5.0 | 6.5 | the man stood on the glowing tubes; he moved |
| Skyguard Battery | 5.5 | 6.0 | one does not see it being built |
| Hammerhead | 5.7 | 7.2 | no pilot behind the glass |
| Fort Gun | 4.6 | 5.5 | from above it is one dark spot; nothing to see while it is built |

A part of the gain in movement of the Lightkeeper and the Refractor comes from [alive.md](alive.md), and the workers at the towers from the thread of the buildings: the new pictures were taken after joining them. The goal of 7 is reached by two of nine. What he said was repaired after he looked, nobody has judged again.

## Not reached

- Fort Gun, towers: nothing special happens while they are put up.
- No pilots behind glass.
- The other ships, aircraft and defences have their crews, lamps and skins, but no judge has seen them.
- The Fledgling shoots three turquoise feathers, but when it flies past its target they leave beside the tail and not from the beak.
- From above, the Fort Gun could be lighter; the beam of the Lens Tower should leave the middle of its lens.
