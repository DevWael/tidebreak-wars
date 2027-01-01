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
