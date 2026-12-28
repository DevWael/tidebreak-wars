# The armoury

Everything that can be built stands in one dock hall by the sea, and all of it can be tried. ARMOURY on the first screen opens it. Nothing is locked, nothing is counted, and nothing in it is saved.

| | |
| --- | --- |
| ![](../design/shots/ARMOURY-hall.jpg) | ![](../design/shots/ARMOURY-near.jpg) |
| ![](../design/shots/ARMOURY-range.jpg) | ![](../design/shots/ARMOURY-giants.jpg) |

## What one does there

| Where | Mouse and keys | Controller |
| --- | --- | --- |
| **The hall** | Pull turns, the right button or WASD walks, the wheel goes near, a click takes a piece. Flags lead to a country, the signs below to a kind | The sticks walk and look, the triggers go near and far, A takes what is in the middle, the shoulders go from country to country |
| **One piece** | Pull turns, the wheel goes near, Left and Right go to the next one, Space shoots, Enter tries it. Flags give it the paint of a country | Both sticks turn, A shoots, Y tries it, the shoulders go to the next one |
| **The range** | A click leads it: to a place, or against somebody. 1, 2 and 3 are how many, F is the ability, Enter begins again | A sends it to the cross in the middle, Y is the ability |

Esc or B goes one step back, at last to the first screen. The cross of the controller goes over the keys on the screen as in every menu.

What one learns there needs no reading:

- **Whom it beats and whom it fears** are pictures of units. They come from the words "Strong against" and "Weak against" of the cards (`ArmouryRange.FoesOf`), so they never say anything else. A click on one calls it to the range, and it fights back.
- **How far it shoots** is a yellow ring on the ground.
- **Where it can go** is a line of green light for some seconds. When the sea is sent in or out, the line moves with it.
- **Numbers** come only for who presses the book.

## Decisions

- **It is on the first screen**, in the row of what is not play, before How to play. There a friend sees it.
- **A live battle on its own map.** The hall, a piece near and the range are one place, `data/maps/armoury.json`. So nothing loads between them, and light, sea, models and sounds are those of a match. The map is in no list of maps (`MapFile.Armoury`).
- **The pieces are no units.** They are drawn by the models of the battle (`Battle.DrawsMore`), and the rules do not know them. On the range real units stand: they are put there with `World.Add` and aim, hit, drown and die by the rules of every match.
- **Nobody wins there** (`Match.Trial`), and there is always power. Nobody has a bonus of a commander or a level. A match that is no trial does not notice any of this.
- **Targets hold still and do not shoot.** Up to three stand there whom the weapon can hurt, the best first. They come again after some seconds, and so does whoever was lost. Who shoots further than it sees gets nearer targets, because nobody looks for it.
- **A wall stands beside them** for whoever can break one. A click on it is the order to shoot at it. It is whole again some seconds after the last shot.
- **The sea needs three seconds** on the range and not ninety, and then it stays (`SeaClock.Shift`). Nothing else may call that.
- **Day is the first light**, because the colours of the countries are true then.
- **The Soviet Union is red, also when it is ours.** The bars above say who is who.
- **The giants stand in the middle**, with a row of tanks before them. NATO goes to the left and the Soviet Union to the right. What both unions build stands in both halves.

## How it stays quick

There are nearly 190 models. With all of them at once the hall would need half a GB on the graphics card. So `game/assets/armoury/` has a coarse shape of each in one file, and one picture with the paint of all. Every piece begins with that. Whoever is larger than 46 points on the screen gets its own shape and paint, one in each picture, and at most 72 have them (`ArmouryView.Refine`).

**After a change to a model, or with a new one**, build the game and run:

```
godot --headless --path game -- --armoury-pack
godot --headless --path game --import
```

Without it a piece looks old from far away and right from near. A model without a stand-in is loaded whole.

What needs no graphics card is done beside the first screen (`Main.EnterArmoury`). When the armoury closes, everything goes.

Measured without a graphics card on the computer of the tests, with the build that players get: 0.4 s from the key to the hall, 0.1 s to the range, 73 MB more in the engine after a visit to every piece than after a visit to none.

## To work on it

- `python3 tools/maps/armoury.py` makes the map.
- `tools/armoury.sh FOLDER "piece=halberd;wait=3;shot=near;try;wait=3;shot=range"` takes pictures. All steps are in `game/ArmouryLook.cs`.
- `PARTS=armoury tools/selftest.sh` plays it with mouse, keys and controller, tries every unit, and reads all pages in English and Arabic. `TrialTests` are about the rules.

| File | What |
| --- | --- |
| `Armoury.cs` | which pieces there are, and where they stand |
| `ArmourySet.cs` | the ribs, lamps, stands and the edge of the quay |
| `ArmouryView*.cs` | the camera, who is near, and what a piece does while one looks |
| `ArmouryRange.cs` | the range |
| `ArmouryScreen.cs` | keys on the screen, mouse and keyboard |
| `PadHand.Armoury.cs` | the controller |
| `Battle.Armoury.cs`, `Main.Armoury.cs`, `UnitModels.Armoury.cs`, `Voices.Armoury.cs` | small doors into the rest of the game |

## What it does not do

- **No tank opens its hatch.** Hatches are no parts of their own in the models ([weight.md](weight.md#not-reached)). Buildings open their doors and work.
- **The giants do not walk in the hall.** They shoot there, and walk on the range.
- **With "me blue, allies green, enemies red" switched on** in the settings, whoever is ours is blue on the range, also from the Soviet Union, as in every match.
- **Stars** stand beside the name, as in a match over the unit. The model does not change.
