# Walls and guns that hold a coast

Every gun, tower, wall and gate of a base: who serves it, how it aims, what one feels when it fires, and what is left when it was hit. Only for the eye: no rule, save or fingerprint knows of it. The brief: [next/strongholds.md](next/strongholds.md). How buildings burn and fall in general: [hits-buildings.md](hits-buildings.md).

![Six guns before and now](../design/shots/strongholds-first.jpg)

![Walls of both sides before and now](../design/shots/strongholds-walls.jpg)

## What one sees

| | |
| --- | --- |
| **It rests** | The gun looks slowly over the land with its barrel down. Its crew stands at the back of the deck. At its foot lie its rounds, boxes, sacks of sand, a drum of cable or barrels of fuel, whatever it shoots with, and where there is room two men stand beside them |
| **Somebody comes, too far away** | The gun turns to him and follows him, and **the barrel stays down**. The men on the ground go inside. So one sees at once which guns cannot reach him yet |
| **He is near enough** | The crew walks to its places, the gun lies on him, and last of all the barrel comes up |
| **It fires** | The barrel jumps back and comes forward slowly, one after the other where there are two. Dust jumps out of the ground around the house and out of the joints of the walls beside it. Cases fly and make a heap that grows. After many shots the end of the barrel glows, and it smokes when the fight is over |
| **After it** | It looks around for some seconds, lets the barrel down, and turns back |
| **It has no barrel** | Storm Coil, Windmill Coil and Falcon Loft tell it by their light: low at rest, it flickers when somebody is there but too far away, and burns when they can hit him |
| **Nearly gone** | It leans away from where the shots came from, and it falls to that side |

**Each in its own way.** The Skyguard Battery jerks from one aircraft to the next. The Sentinel Turret turns quickly and stops without a swing. Pillbox and Fort Gun need a while to start and to stop. The Siege Mortar is the slowest, and the nearer its target, the steeper it stands; at rest it lies almost flat. Lens Tower and Pharos turn like something of glass. The numbers: `Manners` in `game/BuildingModels.Gunnery.cs`.

## Walls

| | NATO | Soviet Union |
| --- | --- | --- |
| **Most coasts** | Panels of cast concrete on a broad foot, a rail of steel | Rough stones below, bricks above, a red beam with stakes |
| **Sand** | Baskets of wire and cloth, filled with earth | Bricks of mud, with beams of palm wood |
| **Snow** | Blocks sawn out of the ice, between posts of steel | A crib of logs, filled with ice |

- **Each piece is made of blocks, and they fall where it was hit:** first the top, below 50 % half of its height, below 25 % only a stump with bent bars is left. They lie at its foot, most of them on the far side.
- **On a slope each piece stands level,** so the line goes down in steps.
- **A gate has two towers with a guard on each.** When somebody comes, one waves him in and the other is at the lever. The three leaves go down one after the other: those of NATO are pressed by oil, those of the Soviet Union go tooth by tooth on their chain.

## How it works

1. **`BuildingModels.Gunnery.cs`** decides what each gun does in a picture. `Battle.Gunnery.cs` tells it whom it looks at: the target that the rules have chosen, or else the nearest enemy up to 1.55 times its range, which it only follows. Each gun looks around every 11 ticks, not all in the same one.
2. **How far the barrel is up, how hot it is and which of two kicks** travels in the length of the three directions of the model, a thousandth of each: nobody sees that, and the list for the graphics card stays as it is.
3. **`tools/blender/heads.py`** makes what hangs in a fork a part of its own, for six guns. **Run it after such a model was baked anew.**
4. **`GunStores.cs`**: what lies beside a gun, and the two men there. **All of it lies in the four corners that a tower leaves free on its own ground,** so no tank drives through it and no neighbour stands in it. A test measures that. Pharos fills its ground, so nothing lies there.
5. **`Mason.cs`** builds out of blocks, `WallShapes.cs` are the walls, `wall.gdshader` paints them and throws single blocks down.
6. **`WallModels.Strikes`** remembers where a shot hit a piece, so the gap is there and nowhere else.

**To look at it:** `tools/guns.py FOLDER pillbox,skyguard` takes ten moments of each gun, from rest to ruin; `wall0` and `wall1` are the walls of both sides. `tools/guns.py sheet` puts them in rows.

## Decided

- **A gun that turns too slowly for a shot jumps to its target in that moment,** because the rules say when a shot leaves. It happens rarely, because it follows its enemy long before.
- **Gates still go down into the ground.** Leaves that swing or fall would go through tanks.
- **A shell falls on its way, so a gun looks higher the farther it shoots.** That also makes the difference between "follows" and "can hit" larger.
- **A gun of the enemy does not look at somebody it has not found.** Otherwise it would tell the player something that the rules keep secret, and the other way round.

![Every gun from its rest to its end](../design/shots/strongholds-strips.jpg)

## The judge

A fresh judge saw 42 pairs, the version before and this one, each pair in an order drawn by lot: 19 guns and both walls, once from near and once from the height of play (205 m, as large as on a screen of 1440 lines). He knew neither which is which nor that one is older.

| | This version | Equal | The one before |
| --- | --- | --- | --- |
| **From near** | 20 | 0 | 1 (Firework Battery) |
| **From the height of play** | 3 (both walls, Siege Mortar) | 18 | 0 |

**So from the usual height most guns look as before.** What one gains there is the walls, and where a gun looks.

What he disliked, in both versions, and what became of it after him. No judge has seen these repairs:

1. Coils, mill and loft gave no sign of an enemy. Their light does now. It shows well at the Storm Coil and weakly at the Windmill Coil.
2. Smoke hid a gun that was badly hurt. Guns smoke less than houses now.
3. **A black tower was clean again in the moment it fell.** Its pieces keep their soot now, and so do those of every other building.
4. The Firework Battery looked ready to shoot while it only followed. Its fan stays flat now and comes up last.
5. Blue guns are only darker when they are nearly gone. Not changed.
6. The Field Turret is too small for a crew. Not changed.

## What it costs

Without a picture, the version of the shared branch and this one in turns, nothing beside them:

| | Before | Now |
| --- | --- | --- |
| **A base with 30 guns and its walls,** script of a picture, five runs (`--stage ... --clock`) | 1.06 to 1.27 ms, middle 1.10 | 1.07 to 1.32 ms, middle 1.17 |
| **A town of 40 buildings,** four runs (`--weigh=town`) | 1.97 to 2.44 ms | 2.00 to 2.81 ms |

The runs lie farther apart than the two versions. If there is a difference, it is below 0.1 ms: the men at the guns and the walls. The size of what each picture asks for is the same in the town: 210 KB.

## Not proven

- **No graphics card.** Everything was drawn by the processor. So the time of a picture on a real card, with its finer walls, is not known.
- **Nobody has played with it,** and the judge saw pictures that stand still. Whether the movement feels heavy is not judged.
- **Nobody has listened.** The sounds are those from before.
- **Mine fields are as they were.** They have no crew and nothing that aims.
- **The Harpoon Pier** was only tried in the test, not in these pictures.
- **Walls of sand and snow** are seen in pictures of this version only, without one from before and without the judge.

