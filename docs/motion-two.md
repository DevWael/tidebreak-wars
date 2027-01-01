# Motion, second part

Bodies lean, turrets look around, and wind blows below what hovers: jobs 3, 4 and 8 of [the second inspection](long-run/second.md). All of it is only for the eye. Speed, ways, sight, aim and damage are as before, and so are saves, replays and matches together. There is no new sound and no new text. What was there before stands in [weight.md](weight.md) and [alive.md](alive.md).

![Skiff Lancer, Wind Rider and Wagon Fort before and now](long-run/motion-two-first.jpg)

![Boar, Hammerhead, Workshop Walker, Strider and Colossus before and now](long-run/motion-two-more.jpg)

## What a player sees

| What | Before | Now |
| --- | --- | --- |
| Wind Rider | Both bikes turned on the spot like one piece | Each rides its own curve, lies down into it, and throws earth from its back wheel. At rest the rider sits up with a foot on the ground and looks around |
| Strider, Workshop Walker | Stiff legs swung, and the feet slid | The knees bend, and a foot stays where it stands until its next step. It leaves a print and dust. At rest the body shifts its weight. The Workshop Walker leaves no tank tracks any more |
| Skiff Lancer and all with a skirt | Dust came from behind, as from wheels | The skirt sinks at rest and fills before it goes. Dust comes out all around, and stands like a wall before the bow when it brakes. The hull slides on, and swings back once |
| Helicopters and drones | The nose dipped a little | The nose goes down to start and comes up to stop, they lie far into a curve, and are carried on a little when they stop |
| Boar | It moved like an airship | It rolls, drops its nose and rears up |
| Iron Zeppelin, Sky Carrier | Nearly level | The nose comes up at the stop, and the hull swings back once |
| Under every rotor | A puff now and then | A ring of dust, snow or spray runs outwards, with blades of grass in it |
| Wagon Fort, Cuirassier, Turtle, Coil Crawler, Colossus, Halberd, Drone Truck | The gun stood still | The turret looks slowly from side to side. A man in the hatch, smoke from the chimney, a turtle that turns its head, sparks between the balls, six men on the decks of the Colossus |
| Workshop Walker | Nothing moved | The crane arm works and sparks |
| Exo Ranger, Sky Trooper | Stiff | The frame of the Exo Ranger waits on bent knees. In a leap both go head first, then feet first |

## How it works

| File | What it has |
| --- | --- |
| `game/UnitModels.Riders.cs` | A bike that steers: it has a speed, a way and a smallest circle, and follows its place in the squad |
| `game/UnitModels.Walks.cs`, `game/unit.gdshader` | The step follows the way on the ground. The shader bends hip and knee so that the foot stays |
| `game/UnitModels.Glides.cs` | The skirt, and a hull that is heavier than its brakes |
| `game/UnitModels.Leaps.cs` | How a soldier lies in the air |
| `game/Soaring.cs` | Aircraft |
| `game/Battle.Wind.cs`, `game/Effects.Wind.cs` | Where wind blows, and what it finds there |
| `game/Alive.cs`, `game/Dressing.Places.cs` | Who looks around, and who stands on a deck |
| `tools/blender/limbs.py` | Which part of a model is a hatch, an arm or a head |
| `tools/soldiers/moves.py` | The movements of riders and exo soldiers |

**A turret that looks around may never look like one that aims.** It turns with at most 0.45 radians in a second, no farther than 42 degrees from ahead, stops for seconds, and with an enemy it is his at once. What aims is there in half a second.

**A bike lies down at most 36 degrees,** its rider sits about 15 degrees more upright, and the second bike turns in a moment after the first. They keep room between them.

**A bike is not where its squad is.** It stays near it, but when the squad turns straight back it comes around in a curve and is up to about 10 m behind for a moment. The ring of a selection stands where the rules have the squad.

**The body goes away from its place by less than 0.75 m** on the ground (the self-test "weight" holds that), and by up to 2.6 m for the largest in the air.

**No new shader.** The knees are numbers of the shader that units have already, so no program is made in a battle.

## For whoever joins the threads

- `soldiers-two` changes `tools/soldiers/moves.py` too. After joining run `python3 tools/soldiers/moves.py rider exo` once: the files in `assets/units/moves` are made from it.
- The lean of soldiers in the turn is theirs. Here is only the leap. Riders go their own way (`Drive`), so "off" and "halt" of `soldiers-two` must leave out `model.Rides`.
- A changed `.glb` has to be imported again.

