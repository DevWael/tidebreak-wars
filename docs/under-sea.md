# The world under the sea

The sea falls and rises, and with it the whole field changes. This is what lies below it: what grows there, what this battle has sunk, and a camera that can go down and look. All of it is for the eye. No rule knows of it, and the fingerprint of a match is the same as before.

## How it was before

Five maps from the usual height and from near, at Ebb and at Flood (December 28, 2026, `tools/look.sh`). What is weakest, the worst first:

1. **The ground that comes out is empty.** On Ember Island and Northern Fjords it is one brown sheet from the edge of the picture to the other: a few birds, rills, nothing that tells of the sea. Every second player looks at this ground when he plans his attack.
2. **Nothing of the battle stays.** A ship breaks in two before one's eyes, and a minute later the place looks as if nothing had been there. At the next Ebb the ground is clean.
3. **There is no below.** The camera stops a metre over the water. Submarines, torpedoes and everything that happens under the surface are a ring and a line of foam.
4. **The shallows are only a colour.** On Salt Coast and Great Delta one sees through clear green water, and there is nothing in it.
5. **Coral Isles is the exception.** It has 6,000 pieces of reef on its flats already. But under water, where a reef lives, there was nothing.

## The plan

| Step | What | Cost for a battle |
| --- | --- | --- |
| 1 | **The floor of the sea.** Patches of what fits the coast, worked out from the heights of the map: no file, no rule | One call for each kind in view, nothing where the sea is deep |
| 2 | **What sinks stays.** The pieces of a ship that broke lie on the floor to the end of the match, and weed grows on them. Saves and replays have them too | One call for each kind of ship in view |
| 3 | **The camera goes under** in photo mode, in replays, in films | Nothing: it is only there while a camera is near the water |
| 4 | **One scene for a friend:** a submarine attack from below, on the range of the armoury | Nothing |

Coral Isles first, from the floor to the surface, then the others.


![The first attack of a submarine on the range of the armoury](../design/shots/under-sea-attack.jpg)

## Decisions

- **It is only decoration, and looks like it.** Where tanks can ever drive only low things lie (up to half a metre). What is taller ends below the hulls at the lowest water. Vents, salvage and buildings stay free (`Battle.KeepFree`).
- **From above weed is a colour of the ground, not a thing.** Single leaves flickered, and mats with a hard edge looked like mines. So from 34 m on it is a soft carpet (`weed_carpet.gdshader`), in the tone of its coast.
- **In a running battle the camera never dives.** One would lose the overview, and the photo mode is one key away. It may go down there, in films, in the scenes at the end and in the armoury.
- **Below one sees nothing that one may not know.** What nobody has seen yet lies in black water, and only units that the picture knows are drawn. Fish flee only from ships that the player sees.
- **The scene is in the armoury**, not on the first screen: there a friend has just chosen a submarine himself. It comes once for each kind of submarine in a visit. A click or a pull ends it, and the key with the boat under the waves leads up and down.
- **The water of the armoury is bluer** than its coast would have it: it is a stage.

## How it works

| Part | Files |
| --- | --- |
| What grows where, from the heights of the map alone | `SeaFloor.cs`, `SeaShapes.cs` (all shapes are made in code) |
| Drawing it: only what is in view, made anew when the camera moves | `SeaFloorView.cs`, `seabed.gdshader`, `weed_carpet.gdshader` |
| Fish | `Shoals.cs`, `fish.gdshader` |
| Sunken ships | `Battle.Sunken.cs`, `src/Saves/Sunk.cs`, `Breakage.cs`, `Collapse.cs` |
| The water around the camera: one sheet takes light away, one adds it; the lower side of the waves; flakes | `DiveView.cs`, `dive_dim`, `dive_light`, `under_sea`, `drift`, `lens` |
| Bubbles, explosions, screws, torpedoes | `Bubbles.cs`, `SeaMachines.cs`, `Battle.Under.cs` |
| The scene in the armoury | `ArmouryView.Under.cs` |
| A ship that sinks, in a film | `FilmDirector.Under.cs` |

`tools/under.sh` takes pictures from under water, `--only=under` is the part of the self-test, and `--no-floor` leaves the floor out, to compare.
