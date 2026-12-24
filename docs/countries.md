# Two unions, ten countries

The owner's decision of December 24, 2026: teams are real countries, each with its own special army and weapons, all equally strong but clearly different. They stand in two unions, as in the Cold War: NATO and the Soviet Union. Every country has its own weapon of mass destruction. This page replaces the invented factions and countries in the [object reference](object-reference.md) and the [game design](game-design.md); those pages are updated as each part is built.

The numbers here are starting points for bot matches and playtests.

## The world

It stays 1961, in the pulp world where the sea rises and falls by tens of metres. NATO and the Soviet Union race for high ground, deep harbours and the vents on the seabed.

| Union | How it fights | Its shared army | Countries |
| --- | --- | --- | --- |
| **NATO and partners** | Fewer, better, further: aircraft, sensors, shields | Today's Concord units and buildings | United States, France, Germany, Saudi Arabia, Malaysia |
| **Soviet Union and allies** | More, tougher, closer: armour, rockets, fortresses | Today's Ironward units and buildings | Russia, China, Egypt, Libya, Iran |

- Saudi Arabia and Malaysia were never NATO members, so they are partners. Egypt bought Soviet arms from 1955 and turned to the United States in the 1970s; Libya bought Soviet arms after 1969. In 1961 both fit the Soviet side.
- The usual match is union against union. A match option, "free alliances", lets any country join either side or fight its own union.
- The third faction of the old design (Meridian) is not a side any more. Its finished models become special units of the countries.

## The countries

Each country has the whole army of its union, plus four things of its own: a bonus, a special unit that replaces a standard one, a weapon of mass destruction, and its flag, colours, paint and crew voices.

| Country | Specialty | Bonus | Special unit | Mass destruction |
| --- | --- | --- | --- | --- |
| **United States** | Air power | Aircraft rearm twice as fast | **Ghost bomber:** unseen until it drops its bombs | **Hammer from Orbit:** heavy rods fall from space along a line you draw |
| **France** | Artillery | Artillery reaches 10% further | **Shoot-and-scoot gun truck:** fires three shells and is gone before the answer lands | **Force de Frappe:** three missiles from a submarine, each with its own target. The submarine needs deep water |
| **Germany** | Armour and engineering | Vehicles out of battle repair themselves slowly | **Panther-class tank:** the best tank in a duel, and the most expensive | **Thunder Gun:** a giant railway gun walks twelve shells across an area you steer |
| **Saudi Arabia** | Air defence and wealth | Held vents pay 10% more | **Desert Shield launcher:** shoots down aircraft, rockets and part of a mass-destruction strike | **Desert Sun:** mirrors in orbit burn a moving beam that you steer |
| **Malaysia** | Jungle and coast | Infantry standing still among trees is hidden | **Sea Tigers:** commandos in a fast boat who board ships and blow up buildings on the shore | **Monsoon:** a storm of lightning over an area. Stronger over water |
| **Russia** | Heavy firepower | Rocket and heavy tank shots do 10% more damage | **Furnace launcher:** short range, burns out everything in cover | **Tsar Bomb:** one huge blast, the slowest to arrive |
| **China** | Mass production | Factories work 10% faster | **Carrier hunter:** a missile truck that strikes ships from very far, if someone can see them | **Dragon Rain:** dozens of rockets over a wide area |
| **Egypt** | Crossings and engineers | Land vehicles do not slow down in shallow water | **Crossing engineers:** lay bridges that stay through a Flood, and cut a new ramp into a cliff with water cannon | **High Dam:** a wall of water rolls in from the sea and sweeps the lowland |
| **Libya** | Desert raiders | Light vehicles are 15% faster | **Desert raider:** a fast armed pickup that repairs itself in the field and shoots while driving | **Ghibli:** a sandstorm crosses the map, blinds and grinds down everything in it |
| **Iran** | Swarms | Drones and small boats cost 15% less | **Drone truck:** launches cheap one-way drones that come in groups | **Thousand Wings:** a sky full of drones that hunt whatever they find in an area |

Where the ideas come from: Egypt's engineers opened the sand wall at the Suez Canal in 1973 with water pumps and laid 25 bridges, and the High Dam at Aswan was begun in 1960. Libya and its neighbours fought a war in the desert with fast pickups in 1987, and *ghibli* is the Libyan name for the desert wind. Malaysia's troops learned jungle war between 1948 and 1966 and guard a long coast with fast boats. Saudi Arabia built one of the largest air defence networks of its time. Iran's navy relies on swarms of small boats. Russia tested the largest bomb ever in October 1961.

## Equal, but different

- **The same budget.** Bonus and special unit together are worth 7 points, as in the old country design. If a country wins more than 53% or less than 47% of 200 bot matches against the average of its union, it is changed.
- **Lesson from Red Alert 2,** which gave each country one special thing: some were always taken and some never, because they repeated what the shared army could do. So each special must open a plan nobody else has, and each must have a clear counter.
- **The tide is part of it.** Egypt loves Rising, France needs deep water, the Monsoon wants Flood, and the desert raiders want Ebb. Every country has one phase in which it shines and one in which it must be careful.

## Weapons of mass destruction

What the research showed: Red Alert 2, Red Alert 3 and Generals all announce such a weapon when it is built, show its place, and run a public countdown (about 6 minutes in Red Alert 3, 10 in Red Alert 2). That countdown is the fun: the whole map must act. Two mistakes to avoid: in Red Alert 3 the price was too high at first and was later halved, and in Generals one side's weapon destroyed about twice as many targets as the others in a community test.

Rules for all ten:

- One building per player: 3,500, a lot of power, first charge 5 minutes, then 6 minutes. Too little power stops the countdown.
- Everybody hears the siren, sees the building and the countdown, and gets at least 10 seconds of warning with the target area on the map. On a hidden map, the building shows as soon as it is finished.
- It never destroys a healthy command structure alone.
- **Equal strength is measured, not guessed.** A test base and a test army stand on a map, each weapon strikes at its best, and the value destroyed must be within 10% of the average. Weapons that need aim or the right tide may score a little more, and easy ones a little less.
- Each has its own counter: scatter, move out of the line, shoot it down, stay out of the lowland, wait inside.
- **The player decides before each match.** The match set-up has a switch, "Weapons of mass destruction: allowed / not allowed", next to "Map: hidden / known", and remembers the last choice. When they are not allowed, nobody can build them, the computer included, and the build menu does not show them. The rest of each country stays as strong, so matches without them are fair too, and bot matches test both ways.

| Weapon | Shape of the damage | What helps against it |
| --- | --- | --- |
| Hammer from Orbit | A thin line | Do not build in rows |
| Force de Frappe | Three middle-sized circles | Hunt the submarine |
| Thunder Gun | Twelve small hits over 20 seconds | Keep moving |
| Desert Sun | A beam that follows your hand | Scatter to all sides |
| Monsoon | Random strikes in a wide circle | Few, sturdy things; stay on land |
| Tsar Bomb | One very big circle | The longest warning: evacuate |
| Dragon Rain | Many small hits, very wide | Shields and repairs |
| High Dam | A wave over all lowland in its path | High ground |
| Ghibli | A slow moving storm | Drive out sideways |
| Thousand Wings | Many small hunters | Air defence |

## Respect

Real countries deserve care, also in a game with a wink.

- Every country is strong, clever and proud. Nobody is the villain, and jokes are about the hammy commanders, never about a people.
- No real people, living or dead. No religion. No ongoing war as a story, and no real massacre or terror attack.
- No chemical or biological weapons.
- Flags, building styles, paint and place names are done correctly. Voices have a light touch, not a caricature.

## What is still open

- Crew voices for ten countries. The computer voices we have speak English well; real languages need a test.
- New models: the special units use models we have (repainted or combined) until better ones exist.
- Which special units come first. Suggested: United States, Egypt, Russia and Germany, then the rest.
