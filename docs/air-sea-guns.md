# Aircraft, ships and guns that live

What fights in the air, on the sea and from a fixed place looked finished and dead: empty decks, blades that stood still, painted glass, shots out of the wrong place. The brief is [next/air-sea-guns.md](next/air-sea-guns.md), the marks of the judges are in [long-run/worst.md](long-run/worst.md). The rules of the game are the same as before: all of this is only drawn.

![Before and after: Pike, Hammerhead, Refractor, Fort Gun, Lightkeeper, Snare](long-run/guns-first.jpg)

![A salvo of the Groundswell, the Lens Tower fires, the Winter Tower closed behind; the repaired canopies of Hush and Stork, the engines of a Kestrel](long-run/guns-third.jpg)

![Each time the old one above the new one: Lamplighter, Snare, Groundswell; Hammerhead, Vanishing Gun at night, Coxswain](long-run/guns-ships.jpg)

## What one sees

- **Crews.** Sailors look out with glasses, scrub, walk their round and stand beside their guns; gunners stand on towers and at forts. They hide behind nothing and take no orders. Who stands where: `Outfits` in `game/Dressing.Places.cs`.
- **Guns that look around.** One without a target turns somewhere, waits, and turns again. One against aircraft sweeps the sky (`Watches`).
- **Blades** that turn are a blurred disc with a shine in it, and one sees them slow down when the engine stops.
- **Glass** that is cut, not painted: the prism of the Refractor, the lens of the tower. The light is followed through the piece itself, so its edges have the colours of the rainbow (`game/glass.gdshader`).
- **Lamps** red to port, green to starboard, white behind, small and sharp.
- **Shots** leave from the tube that one sees, one after the other: `Mouths` in `game/UnitModels.Mouths.cs`. Rockets of an aircraft fly straight ahead and no longer up through the rotor.
- **Ships and water.** Foam lies along each hull: thin, with holes, more of it where the wind comes from, and a second paler layer that lags behind. A submarine that dives shows its back and its dark body under the surface; before one saw only a tower and a gun that floated by themselves. The floats of a Snare ride the waves.
- **Salvos of ships.** The flash lights the deck and the water, the pressure runs over the sea, the wind takes the smoke, the ship rocks a little. A shell that hits a hull throws up water beside it; how high fits the gun.
- **What an aircraft drops** keeps its speed for a moment and falls away under it. Missiles and bombs are painted: a dark body, a yellow ring, nose and fins in the colour of the side.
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

Two of them each saw the old and the new piece from the same places, mixed and without knowing which is which. Both preferred the new one every time. A third saw only the new state of 42 others, see below.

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
| Harpoon Pier | 4.3 | 6.3 | the loaded harpoon stayed on the bow while another one flew; it is gone now until it is loaded |
| Snare | 4.0 | 5.3 | the picture in the menu was the old net; a new one was taken |

A part of the gain comes from others: movement of the Lightkeeper and the Refractor from [alive.md](alive.md), workers and the way a tower is put up from the thread of the buildings. What a judge said was repaired after he looked, nobody has judged again.

### The third: 42 ships and aircraft that nobody had seen

One look at each, no comparison: 6.3 in the middle (near 7.0, above 6.4, idle 5.4, move 6.2, touches the world 6.2, shot 5.3, menu 7.3). Best: Storm Glider 7.7, Zeppelin and Sky Carrier 7.4, Oxcart, Seawall and Noonday 7.3. The lowest three were Hush 3.8, Stork 4.8 and Arrow 4.9, and they led to a mistake of ours:

- **A grey wedge, metres long,** on Hush, Stork, Arrow, Cloudbreaker and Humpback. The glass of a canopy had sides and no ends, so on a body that does not get thinner it went on and on. It has ends now, and `tools/canopies.py` measures how far the glass reaches and stops if that is too far.
- **Red and green lamps in the air beside the wings.** An older pair of lamps did not lean with the aircraft. Whoever has lamps of his own no longer gets it.
- **Bombs that slid back over the wing,** all of them plain white. See above.
- **Engine flames like white sticks.** They are dark at the nozzle now, then blue, then orange, they tremble, and they point where the engine points.
- **The gun of the Winter Tower** was open behind, as the judge of the buildings saw. It is closed.

All of this was looked at in the game, but no judge has given new marks.

## Not reached

- 7 in every question: six of nineteen pieces have 7 in all from one of the judges, hardly one has it everywhere. Weakest are the shots of ships and "does it touch the world".
- The smooth dome of the Sentinel and the dark Boar are as the judge saw them.
- Of the 42, only the lowest three and what others share with them got work. At rest many still move too little (Beeline and Moray 3), and the beams of Noonday and Black Ice are thin.
- At night a wave can hide a few floats of a Snare.
- The Fort Gun is dark from above; the thread of the buildings bakes it anew.
- From above, the thread of the vehicles measured who is known in a real battle: of the few aircraft four in five were. Nightjar was taken for Kestrel, Stork for Boar at night. A hint, not a proof: eleven marks at each height.
