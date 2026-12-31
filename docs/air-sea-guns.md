# Aircraft, ships and guns that live

What fights in the air, on the sea and from a fixed place looked finished and dead: empty decks, blades that stood still, painted glass, shots out of the wrong place. The brief is [next/air-sea-guns.md](next/air-sea-guns.md), the marks of the judges are in [long-run/worst.md](long-run/worst.md). The rules of the game are the same as before: all of this is only drawn.

![Before and after: Pike, Hammerhead, Refractor, Fort Gun, Lightkeeper, Snare](long-run/guns-first.jpg)

![Refractor, Lens Tower, Skyguard Battery, Flak Tower, Wren, Pike](long-run/guns-now.jpg)

![Each time the old one above the new one: Lamplighter, Snare, Groundswell; Hammerhead, Vanishing Gun at night, Coxswain](long-run/guns-ships.jpg)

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
- **Pilots** sit behind the glass: a cut canopy with frames, and in it a head with a helmet and a visor that catches the light. The shape comes from the model itself (`tools/canopies.py`).
- **The Snare** is a heavy net now: ropes and knots, glass floats in cages of cord, weights, weed, and in the middle a buoy with a bell and a lamp. What it catches pulls it under for a moment, and the ropes hold on to the hull.
- **Flags** of the country at the stern of each larger ship.
- **Men duck** when the gun beside them goes off. On a turret they stand behind the barrel and turn with it.
- **The Fort Gun** is new: oak with grain, iron bands, ropes, a barrel of bronze.

## How it is made

Everything besides the model hangs on it in one class, `Dressing`: people, blurs, lamps and glass are four crowds (one draw each), so forty ships cost the same number of draws as one. People are the ones of the towns (`LifeModels.Crew.cs`) and are left out from far away. `--bare` starts the game without all of it, to compare and to measure.

A new model: `tools/deck_places.py NAME` prints how high its decks are, `--rotors` where its blades are. Then one line in `Outfits`.

## What fresh judges say

Two of them, each saw the old and the new piece from the same places, mixed and without knowing which is which. Both preferred the new one every time.

The first saw nine pieces, without the picture of the menu: 4.6 before, 5.9 now. The second saw twelve, with it: 5.1 before, 6.8 now.

| Piece | Before | Now | What is still the worst |
| --- | --- | --- | --- |
| Lightkeeper | 4.7 | 7.0 | from high up the lamp is lost |
| Refractor | 5.0 | 6.5 | the man stood on the glowing tubes; he moved |
| Skyguard Battery | 5.5 | 6.0 | one does not see it being built |
| Lens Tower | 4.5 | 5.8 | the beam left the rim; now it leaves the lens |
| Flak Tower | 4.7 | 5.7 | small flashes; now twice as large |
| Fort Gun | 4.6 | 5.5 | from above it is one dark spot |
| Wren | 3.2 | 5.0 | the fire of the rocket stood upright; it follows the wing now |
| **Second judge** | | | |
| Groundswell | 5.9 | 7.6 | the ship stays still while its guns fire |
| Lenj | 6.0 | 7.1 | the flag hides behind the sail |
| Splinter | 5.4 | 7.1 | the crew ignored its own rockets; they duck now |
| Pillbox | 5.2 | 7.0 | the guards stood on the roof like pegs; they moved and duck now |
| Vanishing Gun | 4.3 | 6.9 | no lamps, and a beam out of empty air; both repaired |
| Coxswain | 4.9 | 6.9 | a thin line for a shot; it has a flash now |
| Lamplighter | 5.6 | 6.9 | the resting gun went through the bow; now it only looks ahead |
| Sentinel Turret | 5.3 | 6.9 | the dome is smooth, without bolts and hatches |
| Hammerhead | 5.3 | 6.7 | the first rockets seem to leave from the rotor; larger flash at the tubes now |
| Boar | 5.1 | 6.6 | almost black in the shade |
| Harpoon Pier | 4.3 | 6.3 | the loaded harpoon stays on the bow while another one flies |
| Snare | 4.0 | 5.3 | the picture in the menu was the old net; a new one was taken |

A part of the gain comes from others: movement of the Lightkeeper and the Refractor from [alive.md](alive.md), workers and the way a tower is put up from the thread of the buildings. What a judge said was repaired after he looked, nobody has judged again.

## Not reached

- 7 in every question: six of nineteen pieces have 7 in all from one of the judges, hardly one has it everywhere. Weakest are the shots of ships and "does it touch the world".
- The harpoon on the bow of the pier, the smooth dome of the Sentinel and the dark Boar are as the judge saw them.
- At night a wave can hide a few floats of a Snare.
- From above, the Fort Gun could be lighter.
- The other ships, aircraft and defences have crews, lamps and skins, but no judge has seen them.
- From above, the thread of the vehicles measured who is known in a real battle: of the few aircraft four in five were. Nightjar was taken for Kestrel, Stork for Boar at night. A hint, not a proof: eleven marks at each height.
