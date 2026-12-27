# Giants

One for each union, the largest thing that has ever moved in this game: a walking fortress. It is built in the open, wakes, walks through the sea itself, can be shot apart piece by piece, and falls in ten seconds. One for each player in a match.

| | **Longlight** (NATO) | **Domna** (Soviet Union) |
| --- | --- | --- |
| What it is | A walking lighthouse on four long, thin legs, 60 m high. Its lantern is its weapon | A walking blast furnace on six short, thick legs, 51 m high. The word is Russian for blast furnace |
| Character | White, calm, exact. One leg after the other | Riveted steel, soot, embers. Three legs at once: every step is a blow |
| Built at | Deep Cradle | Casting Pit |
| Its parts | Lantern, shield ring, drone bay, a leg | Hammer arm, ladle arm, chimneys, a leg |
| Special ability | Great Light | Eruption |
| Strong | Standing in the sea: the water feeds its shield | On dry ground: the furnace is hot |
| Weak | On dry ground its shield does not come back | In deep water its fire goes out |

## Models: the parts and their measures

All in metres, front is +Z, up is +Y, like every model of the game. Every part is a model of its own with its **origin at the joint** by which it hangs, because the game sets each leg on the ground and drops parts that are shot off. The rules know nothing of these numbers; `game/GiantModels.cs` has them.

| File | Origin | Measures |
| --- | --- | --- |
| `longlight-body` | Middle of the hip plane. Hips at (±7, 0, ±7) | Keel with hanging sea-water intakes down to y = -4, octagonal keep y = 0 to 14, slender tower up to y = 26. The plane stands 26 m above the ground |
| `longlight-lantern` | On the axis at the top of the tower (body 0, 26, 0) | Lantern room y = 0 to 8 with the great lens towards +Z, 7 m wide. It turns |
| `longlight-ring` | On the axis of the tower (body 0, 17, 0) | Ring of the shield, 20 m across, on spokes, with 8 emitters. It turns slowly |
| `longlight-bay` | Where it joins the keep (body 0, 7, -8) | Drone bay, reaches 9 m to -Z, 10 m wide, with 6 open cells |
| `longlight-thigh` | Hip | 17 m long along +Z |
| `longlight-shin` | Knee | 19 m long along +Z, slim |
| `longlight-foot` | Ankle | 2 m high (sole at y = -2), 6 m wide, spread like the foot of a wading bird |
| `domna-body` | Middle of the hip plane. Hips at (±9, 0, -10), (±9, 0, 0), (±9, 0, 10) | Belly y = -3 to 6, furnace vessel up to y = 22, furnace mouth in the chest at (0, 6, 12) with a glow behind bars. The plane stands 15 m above the ground |
| `domna-stack` | Foot of the chimneys (body 0, 18, -7) | Three chimneys of unequal height, up to 18 m above the origin |
| `domna-arm` | Shoulder (body ±13, 14, 5) | Upper arm, 11 m along +Z, a crane girder with a piston. Used twice |
| `domna-hammer` | Elbow | Forearm and hammer, 12 m along +Z, the head 6 x 6 x 5 m |
| `domna-ladle` | Elbow | Forearm and ladle, 12 m along +Z, the bowl full of glowing slag |
| `domna-thigh` | Hip | 9 m along +Z, thick |
| `domna-shin` | Knee | 10 m along +Z, a piston in a sleeve |
| `domna-foot` | Ankle | 2 m high (sole at y = -2), 7 m wide, a round slab with teeth |
| `deep-cradle` | Building, 30 x 30 m | A sunken basin with four slender gantries at the corners, 20 m high, white and blue light. A crane arm turns |
| `casting-pit` | Building, 30 x 30 m | A pit with rails, brick kilns and four heavy gantries, 20 m high, a crane that turns, embers in the pit |
