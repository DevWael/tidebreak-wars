# Ships and aircraft

Point 40. All ships and aircraft are made with Blender now, and ships do more with the water they lie in. How a model is made: [models.md](models.md). This page says what is special about these, what each one shows, and what was decided.

## Words for them

| File | What is in it |
| --- | --- |
| `tools/blender/naval.py` | Hulls, houses, windows, funnels, masts, cranes, guns, boats, lamps, and paints for decks |
| `tools/blender/aero.py` | Bodies, wings, engines, rotors, cockpits |
| `tools/blender/models/fleet_*.py`, `flight_*.py` | The models |
| `tools/blender/preview.py` | A look at a model from four sides in ten seconds, without the game: `/opt/blender/bin/python tools/blender/preview.py OUT.png MODEL.glb [--red] [--night]` |

- A ship is seen from the normal height on level 2. What makes it what it is must be there: turrets, funnels, cranes, horns. Rails and ropes are for near.
- **Decks** are most of what one sees. Large ships have planks, small ones and those of NATO dark steel, so that white walls and the colour of the side stand out.
- **The colour of the side** lies on the bow, on the roofs and on the turret.
- **Lamps:** red to port (x > 0), green to starboard, warm or cold windows. At night their light grows.
- NATO: white walls, vaults, glass. Soviet Union: dark riveted steel, brass, fire behind round windows.

## The one idea of each

| Ship | What it shows |
| --- | --- |
| Groundswell | A turret with four long guns that turns on a great brass gear, and a tower of lit storeys between burning funnels |
| Bristler | A hedgehog: a dome with fire in its cracks and forty barrels with brass tips |
| Splinter | Two knives with a burning slit for eyes, and four missiles that show their noses |
| Oxcart | An ox: brass horns on the doors of the bow, eyes, and a ring in its nose |
| Dovecote | A white vault with twelve lit nests, a bird in each, and a deck where they come home |
| Moray | An eel of dark rubber with a line of light along its side, and gills |
| Drawbridge | A castle gate with two lit towers, and the bridge on its chains |
| Coxswain | A stout boat with a fat orange collar and a glowing ball that listens |
| Lamplighter | As before, with a dark deck, a bow in the colour of the side, and lit windows |

| Ship of a country | What it shows |
| --- | --- |
| Beeline | An arrow: a rail gun as long as the ship, with coils that glow toward the bow |
| Seawall | A rampart: thirteen leaning shields around a ball of light |
| Black Ice | A crown of ice crystals on a black hull, with splinters that hover around it |
| Ninelink | A dragon in links: scales, a head with horns, and two guns that are its breath |
| Noonday | A barque of reed that carries a golden mirror to the sun |
| Lenj | A dhow with two sails, turquoise tiles, and four boats on its deck |
| Saltkeep | A fort of rose salt with flat roofs, one long gun and a lamp of salt that turns |
| Hearthlight | An open fire between two hands, and two arms that help |
| Night Net | A bat of the sea: wings of net between black bones |
| Snare | A web with a green eye |
| Ricochet | A dart on wings with one fan in a ring |

## On the water

`Sailing.cs` and `hull_wave.gdshader`. All of it is for the eye. The rules do not know it, so matches stay the same.

- **A bow wave that fits.** The width and the ends of a hull are read from its model at the height of the sea. From them come the curl at the bow, two arms of short crests, low waves between them and boiling water behind the stern. It grows with speed, bends in a turn, and is gone when the ship lies still. All waves together are one drawing.
- **Rolling.** A small boat dances and lifts its bow when it hurries. A large ship rolls slowly. All lean out of a turn, and a salvo of large guns pushes the hull to the other side.
- **At night** red and green light lies on the water beside a ship, and white light behind it. Who hides shows none.

## Decisions

- Pike, Kestrel, Nightjar, Gull and Iron Zeppelin came from Blender before and are good enough beside the new ones, so they stay.
- Ships of NATO have dark decks although their old ones were light: on dark water the white walls and the outline now do that work.
- **Pictures are 1024 points wide, small ones 512.** Twice as many would cost the download 6 to 13 MB for each model and show nothing more from the normal height.
- **Lamps and signs stay on level 1.** `bake.py` leaves small shapes out there, but never one whose paint is named after a lamp, a light or a sign.
- **Letters have plates of their own.** Both sides of a hull share one picture, so letters on the hull itself would be mirrored on one side. `Hull.name` makes the plates.
