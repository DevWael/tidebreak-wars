# The mistakes that were still written down

Judges had written down what looked wrong on each piece: [found.md](long-run/found.md) and [life.md](long-run/life.md). 244 lines were not crossed out, and since then much had changed. This is what became of them. January 1, 2027. The task: [next/open-mistakes.md](next/open-mistakes.md).

## Counted

The pieces were photographed again with the tools of the inspection in the state before this work, and the pictures were held against the lines. Lines of one kind (parts of new buildings that hang in the air) were also measured for all buildings. The verdict for each line is in [open-mistakes.csv](open-mistakes.csv). One pair of eyes decided, so a single verdict can be wrong.

| Verdict | Lines |
| --- | --- |
| Gone before this work | 76 |
| Never true: meant so, or it came from the tool that took the picture | 52 |
| Was still so, and is repaired now | 46 |
| Still so | 37 |
| Still so, and it is an aircraft in the air, which others work on ([next/sky-alive.md](next/sky-alive.md)) | 29 |
| Not seen again | 4 |

**244 lines were open before, 70 are open now.** Only 46 of the difference are repairs.

## The ten worst, and what was done

Worst is: seen from the height of play, on something that is built often, and plainly broken.

1. **A crashed transport helicopter lay in huge flat orange plates.** Aircraft were cut like houses, so columns, floors and a heap of stones came out of them. `CutModel.Manner.Flies` says now that it is none. `breaking` checks that nothing but a building has such pieces.
2. **Over the holes of damaged buildings things hung in the air:** dishes, guns, lamps, the muzzle of the Thunder Gun. 69 pieces on about 30 kinds of buildings. What turns keeps the walls it stands on, a mast falls with its roof, and what no longer hangs together with the ground falls too (`game/Collapse.Held.cs`). Now 0, and `lightfire` measures it for every building. Flames no longer stand in the middle of an empty hall either.
3. **Parts of a new building were there before what holds them:** 225 parts by height alone, now 0 (`game/RiseModel.Order.cs`, measured in `rising`).
4. **Plates of a house that goes up hung in a cloud above it.** Soviet plates are lifted half a metre and not two, and roof plates of NATO open half as wide.
5. **A fired rocket was still there:** on the Steppe Raider, on the Lenj boat, in the tube of the Grenadiers. It is gone until the next one is loaded (`tools/blender/racks.py`, `game/UnitModels.Racks.cs`).
6. **At night the beam of a building started beside its lamp,** and some without a lamp had one. It starts at the real lamp now, also when that turns.
7. **Plain blocks flew out of explosions.** The larger ones have dents, stains and soot. Some still look pale and flat.
8. **Soldiers and crews stared.** `tools/soldiers/eyes.py` paints calm eyes into the finished pictures. Cloth in deep shade is no longer black, and the tape on the vests of NATO's sailors does not glow by day.
9. **The Snare hung above the sea.** Its glass balls lie in the water.
10. **The smoke under Sky Troopers and Exo Rangers was a string of beads.** It is closer and uneven now. Single puffs are still seen.

![Above how it was, below how it is](open-mistakes/worst.jpg)

The thirty best pairs, above before and below now: [1](open-mistakes/pairs-1.jpg), [2](open-mistakes/pairs-2.jpg), [3](open-mistakes/pairs-3.jpg). They were chosen because the change is seen in them. The twenty of the judge were not.

## What the judge said

A fresh judge saw twenty pairs without knowing which side is which. They were drawn by lot from 59 pairs of pictures of pieces this work touched, and five were the same picture twice.

| | |
| --- | --- |
| The new one has fewer mistakes | 2 (Grenadiers, the beam of the Airship Mast), both fairly to very sure |
| The old one has fewer | 1 (Sky Trooper: flames beside the pack), least sure |
| No difference | 12 |
| The same picture twice | 5 of 5 found to be the same |

So in an ordinary moment most of this is **not noticed**. The lot brought no helicopter, no Pharos and no raider, and the Lenj boat only as the same picture twice. What the judge still found most broken was parts of new buildings in the air, above all the War Hangar, the Harbour Command and the Dry Dock. After that the roofs of NATO were changed once more (the second half of point 4). Nobody has judged that again.

## Measured

| | |
| --- | --- |
| A battle of 300, scripts of a picture (`--weigh=fight`, Storm Coast, seven runs each in turns, middle of the middles) | 4.36 ms without this work, 4.17 ms with it; single runs lie between 3.9 and 4.8 |
| `--budget` | passes |
| `tools/check.py` | 0 problems |
| Parts that pass | `lightfire`, `breaking`, `rising`, `alive`, `ships`, `wrecks`, `weight`, `warriors`, and with a window `units` and `night`. Without a window those two fail in one check each, and so does the state before this work |

## Decided

- "Comes by itself, no builder is seen" counts as gone: workers stand beside every building that goes up.
- "Is there from one picture to the next" counts as never true: seconds lie between two pictures of such a row.
- A gun that pierces shoots through its target. That is meant.
- Chimneys that stand before the house is there are meant: they push up out of the base.
- The Rusalka, the Understudy and the Cracker keep their own eyes.

## Still so

- Brine Extractor: on sand: it stands on a bare grey box that sticks out of the slope
- Airfield: on snow: thick snow on the pads, but almost none on the hangar roof
- Submarine Pen: front, 15 m: the submarine hangs above the water instead of lying in it
- Sunflower Array: on sand: a flat grey plate sticks out of the slope beside the base
- Monsoon Tower: falls, 1.8 s and 3.5 s: the lightning arms fall as solid white sticks
- Monsoon Tower: on snow and sand: the water takes the colour of the ground
- Steppe Raider: at night: a white block of light covers the windscreen
- Hacker: from 205 m, by day and night: the round dish becomes a cut white square with a line
- Crystal Spire: in the menu: the crystal is pale pink, on the field it is orange
- Longshot: front, behind and on snow: the rifle is as thin as a wire
- Blade Dancer: shot, 0.05 s to 1 s: he stands in the front of the tank, below its guns
- Wind Rider: does nothing: the bikes stand upright with no foot on the ground
- Wind Rider: on snow: the two bikes run into each other
- Frost Walker: behind, 15 m: the glowing hose is a stiff ring around the waist
- Workshop Walker: falls, 0.9 s and 1.8 s: plain red and blue blocks without surface fly about
- Groundswell: behind, 15 m: the flag hangs through the crane at the stern
- Dovecote: shot, 0.05 s: the drone appears above the roof and not out of a hole
- Sky Carrier: shot, 0.05 s to 1 s: no flash and no line from the ship, only blue sparks at the target
- Ninelink: shot, 0.5 s: the second tower fires straight into the back of the head
- Haversack: front, 15 m: the nose of the cockpit glass has a hole
- Deep Cradle: on sand: the water is covered with sand colour
- Rusalka: in the menu: the feet are cut off
- Harbour Command: is put up 5: a loose piece with a round hole stands on top of the dome
- Riflemen: start 1 to 2: the sitting man is on his feet at once
- Airfield: rest 1 to 6: a work frame stands on the finished landing pad
- Panther: start 3 to 6: the dust rises on one side only
- Airship Mast: does nothing 1 to 6: dark plates fly round the roof without a holder
- Falcon Loft: is put up 4: the falcon hangs in pieces in the air over the tower
- Sky Trooper: starts 1 and 2: a fire ball and black smoke burst between the men
- Shield Bearer: start 1 to 2: both swing round a quarter turn at once
- Summit Guard: does nothing 1 to 6: the standing man holds his rifle at the other man's head
- Wind Rider: starts 1 and 2: the bikes swing round on the spot
- Wind Rider: does nothing 1 to 6: they stand upright with both feet up
- Frost Walker: does nothing 1 to 6: the glowing hose is a stiff ring under his back
- Deep Cradle: is put up 1: the pool is full of water before anything else stands
- Casting Pit: rest 1 to 6: thin dark bars hang in the air above the crane tops
- Longlight: start 1 to 4: the light beams end in white blobs in the air

Aircraft in the air: see the csv. Not seen again: Oil Rig (is put up 4 and 5: the flame is there as a dark solid lump before it burns); Volt Trooper (rest 1: a white stick hangs in the air before his hand); Clay Guard (rest 2: a brown lump is suddenly beside the head of the man behind); Link (stop 1 to 6: it does not stop, it sails on through the picture).

## Not proven

- Nobody has seen any of this on a real graphics card. All pictures come from a slow stand-in.
- The eyes were looked at in close pictures while they were made. No judge saw them.
- Men on a rim without a rail: not looked at.
- The simple renderer (`gl_compatibility`) still shows the fired rocket on the raider and the boat: there is no room for the number there.
