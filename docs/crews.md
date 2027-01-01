# Crews with faces

The brief is [next/crews.md](next/crews.md). Everybody who stands on something has the body, the face and the cloth of a soldier now: on guns, ships and decks, in hatches, and the workers of a base. Only for the eye: they are no targets and block nothing. The walls that were made in the same round are at the end.

![Before and now: three crews and two walls](long-run/crews-first.jpg)

## Who they are

| | NATO | Soviet Union |
| --- | --- | --- |
| **At sea** | Dungarees, a shirt in the cloth of the country, a life vest, a round white cap, a knitted one or one with a peak | Boots, a jacket over a striped shirt, a life vest, the flat cap with two ribbons or one of fur |
| **At a gun** | Helmet with cups over the ears, plates, goggles | A padded jacket, a steel helmet, straps of leather |
| **In a base** | Overalls, a vest with bright bands, a hard hat, tools | A padded vest, an apron of leather, a flat cap or a welder's goggles |
| **In a hatch** | Plates, goggles on the helmet | The cap with its padded ridges, a collar of fur |
| **On guard** | The Riflemen themselves | The Conscripts themselves |
| **Cook and nurse** | All in white, with a band in the colour of the side | the same |

Each of them has three faces. Coat and skin are those of the country, vest and cap band have the colour of the side: from above that is what one sees of them.

## What they do

They look out through field glasses, scrub the deck with a brush, rub their hands and blow into them, show somebody the way, lay a gun with a wheel and a sight, take a round from below and push it home, duck with their hands over their ears when the gun beside them fires, weld with a shield before the face, hammer, carry crates, sit on the benches of the Sea Tigers, and lean on the rim of a hatch. In the yard of the barracks they march in step or stretch, all together.

On a ship that burns nobody stands calmly on deck any more.

## How it works

| File | What it has |
| --- | --- |
| `tools/soldiers/crews.py` | The bodies, built like the soldiers (`recruit.py crew-sailor`), and what they take into their hands |
| `tools/soldiers/posts.py` | Their movements, written into `game/assets/units/moves/crew.bin` |
| `game/Posts.cs` | Draws them: one drawing for each kind and level of detail, whatever the number of men |
| `game/Dressing.cs`, `Dressing.Places.cs` | Who stands where on a model, and what he does there |
| `game/LifeView.Posts.cs` | The workers of a base |
| `game/Crew.cs` | Hatches |
| `game/Inspect.Crews.cs`, `tools/crew_looks.py` | Pictures of each man from near |

- **They go through the shader of the soldiers** (`soldier.gdshader`), so nothing new had to be compiled. A movement is a row of a picture, and the processor moves no bone.
- **What a man does not use lies 40 m below the sea.** A brush, a round, a crate and the post with the wheel belong to the model of the man; the movement brings them into his hands. So no extra drawing is needed.
- **Each man remembers his last movement** and goes over to the next in half a second. From afar nobody would see it, so there it is left out.
- **A new post:** a line in `Dressing.Places.cs`. `tools/deck_places.py NAME` tells how high the deck is there.
- **A new movement:** a function in `posts.py` and its name in `Dressing.cs` or `LifeView.Posts.cs`.

## Found on the way

- **In each squad of Riflemen and Engineers one man had no hands.** Which man of the squad has a part was added twice for the hands (`fist` in `body.py`). Both are made anew.
- **Faces were white as chalk** in the sun, those of all soldiers. Skin is painted darker now, and one sees from which country somebody comes.
- **Hornets and Night Cranes flew through each other.**
- **Half of the crews stood in something:** in a wall, on a parapet, in the air or where the gun turns. `tools/crew_places.py` measures it for everybody, and `--repair` finds the nearest good place. Who stands on a tower with a turning gun goes round with it now.
- **Balls of light hung in the air.** Each searchlight was set by one rule for all guns, and each lamp of a building in the middle between its windows. Now both lie on the metal or on the glass (`BuildingModels.Watch.cs`, `tools/building_lamps.py`).
- **The workers of a base and their boxes were there from one picture to the next** when a house was finished or damaged. They go in, and come out again with their things.
- **The flames of both oil refineries** were hard bodies. They lick and lean, like the one of the Oil Rig.
- **Skin in the shade was almost black,** with holes in place of the eyes, and so were black trousers.

In [found.md](long-run/found.md) and [life.md](long-run/life.md) what is repaired is crossed out. Much of it had been repaired by other work since: no flame of a damaged machine hangs in the air any more (the test `lightfire` measures 12,216 of them), and dirt that is thrown up is torn lumps.
- **Workers lost their crate.** When one of them had no free ground, all after him got the number of somebody else and began their movement anew. Everybody keeps his number now.

## The walls

Skyguard Battery, Oil Rig, Ash Mast, High Dam Sluice, Thousand Wings, Orbital Uplink, Submarine Pen, Crystal Spire, Ricochet and Lenj boat: what each got, and how one sees how far the Ash Mast is loaded, stands in [long-run/crews-walls.md](long-run/crews-walls.md).

## What a blind judge said

30 pairs, before and now, left and right mixed; the judge did not know which was which. Marks from 1 to 10.

| | Pairs | Before | Now | Prefers now | No difference | Prefers before |
| --- | --- | --- | --- | --- | --- | --- |
| Crews from near | 8 | 2.0 | 6.5 | 8 | | |
| Workers of a base | 3 | 3.7 | 5.3 | 3 | | |
| Walls from near | 10 | 4.3 | 6.1 | 8 | 2 | |
| The same from the height of play | 8 | 5.8 | 6.1 | 4 | 3 | 1 |

One more pair, the Flak Tower, is not counted in the marks: the judge preferred the new one but gave it the lower number, so the two were most likely mixed up.

**The goal of 8 is not reached.** Two crews have had an 8 (Pulse Array, Fort Gun), the others 5 to 7.

What the judge wanted repaired, and what came of it:

| Wish | |
| --- | --- |
| The Ash Mast has lost its glow, and from above it was better before | Its rock glows dully also when it is empty |
| Dark clothes are black in the shade | Lighter |
| Hands that carry nothing | The crate is there |
| White specks at the belt | Painted over |
| Men who do nothing | More of them serve at a wheel, look out or rub their hands |
| Eyes that stare, a face like a mask | Open: all soldiers have the same face |
| Men on roofs and rims without a rail | Open |

**After these repairs** the same judge saw ten pairs again, in a new order, among them both of the Ash Mast and the Flak Tower. It preferred the new state in all ten.

| | Before | First look | Second look |
| --- | --- | --- | --- |
| Fort Gun | 2 | 6 | 8 |
| Lenj boat | 2 | 7 | 7 |
| Flak Tower | 2 | not clear | 7 |
| Winter Tower, Shield Dome | 2 | 6 | 6 |
| Iron Watch | 2 | 5 | 5 |
| Workers: Gold Refinery, War Hangar | 4, 3 | 5, 6 | 6, 6 |
| Ash Mast from above | 6 to 7 | 5 | 7 |
| Ash Mast from near | 5 | 5 | 7 |

Still open: who stands on a gun housing or a rim has no reason to be there and no rail, while the man at the wheel of the Fort Gun shows how much a task helps; the eyes stare; the white patches on the vest of NATO's sailors shine too much; and a worker in deep shade is harder to see than the old one in yellow. Trousers were made a little lighter once more after this look.

![Before above, now below: Flak Tower, Iron Watch, Winter Tower, Lenj boat, Pulse Array, and the workers of a Gold Refinery before (left) and now](long-run/crews-pairs.jpg)

## What it costs

| | Before | Now |
| --- | --- | --- |
| **Processor,** a base with 40 buildings, scripts of a picture, middle of five runs in turn | 2.94 ms | 2.73 ms |
| Of it the life of the bases | 0.72 ms | 0.52 ms |
| **Processor,** battle of 150 against 150, middle of six runs in turn | 2.99 ms | 3.03 ms |
| **Download,** as the game packs it (`tools/blender/growth.py`) | | + 27.5 MB, of it walls 7.6 |
| `--budget` | | passes |

The base got cheaper although its people got bodies: who stays at his place looks for free ground once in a second and not in every picture. Single runs lie up to 15 % apart. The battle was measured before the last repairs, and both before the join with [lighter](next/lighter.md).

The test `rising` passes alone (at most 3.6 to 8.6 ms, 10 are allowed). It went over twice while other games ran on the same computer: 11.1 and 17.3 ms.

## Not proven

- On a real graphics card nobody has looked at it. All pictures come from a software renderer.
- No judge saw the commanders in their hatches and the nurses from near. I looked at two tanks for twelve seconds each: both come up, look around and lean on the rim.
- How the crews look in the thick of a match, for an hour: judges saw stills.
- Of the mistakes in found.md and life.md about 240 were not looked at again.

