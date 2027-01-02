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

## The rules

`src/Rules/Giant.cs`, `World.Giants.cs` and `Match.Giants.cs` have them. Numbers of the units and weapons are in `data/game/units.csv` and `weapons.csv`.

**Building.** The dock is a large building of 30 x 30 m. When it is placed, the giant begins by itself. Everybody hears one deep sound, sees a ring on the small map, and sees the dock itself through the clouds until the work is over. The dock costs 2,000 and the giant 7,000, and it takes 3 minutes 40 with full power. Whoever breaks the dock before that has stopped the giant: the money is gone, and the owner may try again. A player who has had his giant gets no second one in this match.

**Waking.** Nine seconds: steam, lights, water that runs off, and it stands up. It cannot fight yet, and it can be hit.

**Walking.** The feet are real. Each one stands at a place of the map, and the rules lift it and set it down. Where it comes down soldiers die, tanks, walls and houses break. Friends are spared, and a foot steps beside buildings of its own side. A giant goes in a straight line over cliffs, sea and walls. Only large buildings of its own side make it go around. No other unit is ever in its way, so it cannot get stuck.

**Aiming at parts.** Nobody clicks on a part. Each unit has its own habit:

| Who shoots | At |
| --- | --- |
| Soldiers and ships | A leg |
| Aircraft | The back: drone bay, chimneys |
| Whoever shoots 80 m or farther | The great weapon: lantern, ladle |
| All others, and giants | The side: shield ring, hammer |

A hit counts for the part and for the whole. A part that is gone falls down, does nothing more, and leaves money. Without a leg the giant limps at 55% of its speed.

**The sea.** The shield of the Longlight fills again only while it stands in deep water. On dry ground it fades to nothing in 30 seconds. The Domna loses its fire in deep water: no slag, no eruption, 65% of its speed, and 25% more harm from every hit.

**The fall.** Ten seconds. After eight it hits the ground, away from whoever felled it, and crushes everything along 58 or 44 m, friends too. The wreck stays for the whole match. Everybody hears the fall, so everybody who knows the ground sees the wreck there, also through the fog. Soldiers behind it take 35% less. Four heaps of money lie along it, each worth 6% of its price.

**Fair play.** Nobody can freeze, pull, take over or carry a giant. A big weapon takes at most 35% of its health. It repairs at a quarter of the usual speed. Two giants that see each other go for each other.

**The last wave.** In survival the 20th wave and every tenth one after it bring a giant.

**Switch.** "Giants" in the rules of the match, on at first. A match without it has the same fingerprint as before.

## The computers

`src/Rules/Builder.Giants.cs`. All levels use giants.

- **When to build:** it has an income of 1,000 to 1,500 a minute (by level), an army that can guard the base, and no attack at home. It must not be far ahead: whoever is far ahead ends the match with the army he has. `Worth` compares the giant with the best tank, as for every other unit.
- **Saving:** while the giant or its dock waits for money, no new units are begun, as long as enough guards are there.
- **Leading:** it goes out with its own tide, the Longlight at high water and the Domna at low water. It meets an enemy giant, or defends the base when somebody is at the door. Badly hurt it goes home to its dock.
- **Answering:** an enemy dock at work comes first, for tanks and for bombers. A giant near the base is attacked by everybody together, in its weak hour. When it is at the walls nobody waits for that.
- Easy does neither of the last two.

## The screen

- `GiantModels.cs` puts the parts together. It bends each leg between hip and foot, and the body goes up and down with the ground under the feet. In the dock the giant grows from the ground up with a hot edge, and cranes set down what it carries.
- `Battle.Giants.cs` has what happens, `Effects.Giants.cs` the steam, dust, water and fire, `giant.gdshader` the skin, and `tools/sounds/giants.py` makes the sounds.
- Whoever breaks a dock sees the unfinished giant fall with it (`Half` in `GiantModels.cs`): its legs give way, it comes down between them as far as it was built, one leg breaks off, and what the cranes had set on it drops. After 48 s it goes into the ground with the ruin. It is only for the eye: no cover and no money.
- Trees near a foot lean away and swing back (`treads` in `plant.gdshader`).
- At night the lantern of the Longlight sweeps over the land, and the Domna lights the ground around it like a furnace.
- `Battle.Slag.cs` and `SlagView.cs` have what the Domna throws, `Battle.Ray.cs` the cut of the Longlight, and `Battle.Stride.cs` the weight of their steps. How it looks and what it costs: [giants-two.md](giants-two.md).
- A click anywhere on the body takes it. There is no new button: orders are those of every unit, and F is its ability.

For pictures: `tools/stage.sh FOLDER "longlight,0,240,260;domna,1,330,260" "14,285,262,150,a"`. For a dock add `--giants --grown=PERCENT`.

## Measured

`dotnet run -c Release --project src/SpeedTest -- giants MATCHES LEVEL [teams=2v2] [map=...] [off] [story]`.

| Matches | Matches with a giant | Owner of a Longlight wins | Owner of a Domna wins | First owner wins | The same without giants |
| --- | --- | --- | --- | --- | --- |
| 110, Wadden Sea, Medium, 1v1 | 68 | 59% of 54 | 55% of 54 | 56% | 48% |
| 24, Wadden Sea, Hard, 1v1 | 17 | 56% of 16 | 61% of 13 | 64% | 52% |
| 10, Great Delta, Admiral, 2v2 | 10 | 50% of 20 | 50% of 20 | 70% | not measured |
| 2, Storm Coast, Admiral, 4v4 | 2 | 57% of 7 | 57% of 7 | 50% | not measured |
| 24, Salt Coast, Hard, 1v1 | 22 | 70% of 10 | 0 of 11 | 37% | not measured |
| 48, Salt Coast, Medium, 1v1 | 37 | 54% of 13 | 0 of 13 | 27% | 27% |
| 16, Amber Estuary, Medium, 1v1 | 14 | 57% of 7 | 37% of 8 | 46% | 38% |

**Not reached: Salt Coast.** There the Soviet Union loses most matches, with giants (8 of 32 won on Medium, 3 of 18 on Hard) and without (4 of 16 on Hard). A computer builds a giant when it needs one, so there it is mostly the losing side that has a Domna. The first owner wins as often as the same player without giants, 6 of 22 both times. So the giant changes nothing there, and it does not save the Soviet Union either. The map needs its own balance.

Easy computers build one in only 2 of 16 matches, too few to say anything.

The last column plays the same matches again without giants. It says how often the same players win anyway.

**Time.** A tick with eight computers of the level Admiral, 4v4 on Storm Coast, and seven giants in each match: 2.12 ms on average, the worst 95 ms. The same without giants: 2.34 ms and 104 ms. Eight giants that fight in the middle of the map at the same time (`full`), beside eight computers: 2.09 ms on average over four minutes, the worst 21 ms. The limit is 50 ms.

**Without the switch nothing changes.** Six matches of `bases 6 Medium Medium` give the same numbers as the version before the giants.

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
