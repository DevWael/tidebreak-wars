# Two unions, ten countries

The owner's decision of December 24, 2026: teams are real countries, each with its own special army and weapons, all equally strong but clearly different. They stand in two unions, as in the Cold War: NATO and the Soviet Union. Every country has its own weapon of mass destruction. This page replaces the invented factions and countries in the [object reference](object-reference.md) and the [game design](game-design.md); those pages are updated as each part is built.

The numbers here are starting points for bot matches and playtests.

Later the same day the owner replaced three countries: Pakistan came for Saudi Arabia, North Korea for Malaysia and Ukraine for Libya. Ukraine stands with NATO and North Korea with the Soviet Union, so both unions still have five. Their weapons and units were chosen again to fit them.

## What is in the game

| Part | State |
| --- | --- |
| Choosing a country, for you and the computer | Done. The match set-up has all ten, with flag, specialty, bonus and the tide each one likes, and remembers the choice |
| Choosing it by its army | Done: the army large, everything that only it has, and only advantages one can feel: [ten-countries.md](ten-countries.md) |
| Bonuses | Done for what exists: see "Bonus today" below. They count in matches with bases. In a match for the vents everybody gets the same free units, so there a country is only a look |
| Paint and flags on the battlefield | Done. `game/paint.gdshaderinc` has the coats, `Flags.cs` the flags on their poles |
| The army of each union | Done. NATO and the Soviet Union have buildings and units of their own: see [armies.md](armies.md). Without countries NATO and the Soviet Union win equally often |
| Attack drones, lasers and jamming | Done for both: Shrike, Lightkeeper and Hush for NATO, Hornets, Flak Tower and Static for the Soviet Union |
| Nuclear missile | Done: silo, public countdown, red area for everybody, launch, blast, cloud, and fallout that the sea washes away. The computer builds it, uses it, hunts yours and drives out of the red area. Heavy air defence near the target can shoot it down, but never surely |
| National weapons | Done, all ten: buildings, looks, sounds, controls, and a computer that builds and uses them. The match set-up has "All", "No nuclear missiles" and "None" |
| Special units | Done, all ten: see "Special units" below. The computer builds and uses them |
| Upgrades | Done: three for each union and one for each country, that fits its character. See "Upgrades" in [rules.md](rules.md#upgrades) |
| Voices | Done: the special unit of each country has a crew of its own, with 12 lines |
| Commanders | Done as written lines, with a place for voices and portraits: see [commanders.md](commanders.md) |

The code: `data/game/countries.csv` holds the numbers, `src/Rules/Country.cs` works them out for each type of unit, `game/Nations.cs` has the words, `game/SetupScreen.cs` the match set-up. `dotnet run -c Release --project src/SpeedTest -- countries 200 Medium plain` measures all ten.

## The world

It is 2035, and the Soviet Union never fell. The Moon still pulls the sea up and down by tens of metres, and NATO and the Soviet Union race for high ground, deep harbours and the vents on the seabed. (Until December 24, 2026 the game was set in 1961. The owner wants weapons of today and of the 2030s, not only old ones.)

The armies mix three ages: proven classics that everybody knows, the weapons of today, and what laboratories test now for the 2030s. The tone keeps its wink, with bright colours and hammy commanders.

| Union | How it fights | Its shared army | Countries |
| --- | --- | --- | --- |
| **NATO and partners** | Fewer, better, further: aircraft, sensors, shields | Today's Concord units and buildings | United States, France, Germany, Pakistan, Ukraine |
| **Soviet Union and allies** | More, tougher, closer: armour, rockets, fortresses | Today's Ironward units and buildings | Russia, China, Egypt, North Korea, Iran |

- Pakistan and Ukraine are not NATO members, so they are partners. Pakistan joined two Western alliances, SEATO and CENTO, in the 1950s. Ukraine is its own master here: in this world, too, it left the Soviet Union, long before the game begins. North Korea signed a treaty with the Soviet Union in 1961. Egypt bought Soviet arms from 1955 and turned to the United States in the 1970s; in a world where the Soviet Union lived on, it stayed on its side.
- The usual match is union against union. A match option, "free alliances", lets any country join either side or fight its own union.
- The third faction of the old design (Meridian) is not a side any more. Its finished models become special units of the countries.

## The countries

Every country can build the nuclear missile, which is the same for all. Each also has the whole army of its union, plus four things of its own: a bonus, a special unit that replaces a standard one, a weapon of mass destruction, and its flag, colours, paint and crew voices.

| Country | Specialty | Bonus | Special unit | Mass destruction |
| --- | --- | --- | --- | --- |
| **United States** | Air power | Aircraft rearm twice as fast | **Ghost bomber:** a stealth aircraft with two drone wingmen, unseen until it drops its bombs | **Hammer from Orbit:** heavy rods fall from space along a line you draw |
| **France** | Artillery | Artillery reaches 10% further | **Shoot-and-scoot gun truck:** fires three guided shells and is gone before the answer lands | **Force de Frappe:** three missiles from a submarine, each with its own target. The submarine needs deep water |
| **Germany** | Armour and engineering | Vehicles out of battle repair themselves slowly | **Panther-class tank:** the best tank in a duel, and the most expensive. Its active protection shoots down the first rocket that comes near | **Thunder Gun:** a giant electric railgun walks twelve shots across an area you steer |
| **Pakistan** | Air defence and brine | Held vents pay 10% more | **Markhor launcher:** missiles and a laser shoot down aircraft, drones, rockets and part of a mass-destruction strike. Named after the national animal, a wild goat with great horns | **Monsoon:** a storm of lightning over an area. Stronger over water |
| **Ukraine** | Steppe raiders | Light vehicles are 15% faster | **Steppe Raider:** a fast pickup with guided missiles and a small scout drone. It repairs itself in the field and shoots while driving | **Sunflower:** mirrors in orbit open like the petals of the national flower and burn a moving beam that you steer |
| **Russia** | Heavy firepower | Rocket and heavy tank shots do 10% more damage | **Furnace launcher:** short range, burns out everything in cover | **Tsar Bomb:** a giant aircraft carries one huge bomb. The slowest to arrive, and it can be shot down |
| **China** | Mass production | Units cost less and are made faster | **Carrier hunter:** a hypersonic missile truck that strikes ships from very far, if someone can see them | **Dragon Rain:** dozens of rockets over a wide area |
| **Egypt** | Crossings and engineers | Buildings cost less, and land vehicles do not slow down in shallow water | **Crossing engineers:** a crew with bridge-laying robots. Their bridges stay through a Flood, and their water cannon cut a new ramp into a cliff | **High Dam:** a wall of water rolls in from the sea and sweeps the lowland |
| **North Korea** | Raids from the sea | Infantry standing still among trees is hidden | **Sea Tigers:** commandos in a fast stealth boat who board ships and blow up buildings on the shore | **Ash Storm:** a cloud of volcanic ash crosses the map, blinds and grinds down everything in it |
| **Iran** | Swarms | Drones and small boats cost 15% less | **Drone truck:** launches cheap one-way drones that come in groups | **Thousand Wings:** a sky full of drones that hunt whatever they find in an area |

**Bonus today.** The numbers come from bot matches and stand in `data/game/countries.csv`; the match set-up reads them there. Some bonuses in the table above wait for units that are being built. Until then the country has another one that fits it:

| Country | Now | Later as well |
| --- | --- | --- |
| United States | Aircraft cost less, and units see further | Aircraft rearm twice as fast |
| France | Everything that reaches 70 m or more reaches further: ships and turrets | Artillery |
| Germany | Vehicles repair themselves after 10 seconds without a hit | |
| Pakistan | Extractors pay more | |
| Ukraine | Light vehicles are faster | |
| Russia | Tanks and other heavy vehicles do more damage | Rockets |
| China | Every unit costs a little less, and factories make them faster | |
| Egypt | Buildings cost a little less, shallow water does not slow tanks down, and sea legs cost half | |
| North Korea | Ships and hovercraft are faster | Infantry among trees is hidden |
| Iran | Hovercraft cost less | Drones |

**What the first 2,000 matches taught.** Speed was a disadvantage: the two fast countries of that time, Malaysia and Libya, won only 28% and 35%. A fast hovercraft came to the salvage first, stopped, and a unit that stands still is always hit, while the second one was still moving. So now whoever is faster than normal is also harder to hit while moving. And money decides more than guns: 10% more from the extractors won 68%, 10% more damage only 54%.

**What it takes to keep them equal.** After every change to the units the countries drift apart, and the reason is seldom the bonus. On December 24, 2026 France, Russia and China never built their special units, because these were not worth their price, and Saudi Arabia won 75% with a launcher that the computer never bought: it did not know what the launcher was for. So look first at what is built, then at the numbers. Everything that is tuned stands in `countries.csv`, `units.csv` and `weapons.csv`, and the match tool reads other tables without a new build:

    dotnet run -c Release --project src/SpeedTest -- countries 200 Medium plain why only=china bonuses=FILE units=FILE guns=FILE

`plain` lets each country play against its own union without a country. `why` also says how much of its army is its special unit. Few percent decide a lot: buildings for 8% less moved Egypt from 43% to 81%, because the beginning of a match is all buildings.

**Where they stand.** The numbers for 0.33, measured on January 1, 2027 in the usual match of the game, between computers, one against one: slow sea, weather, places, powers, giants and wild land as a player gets them who changes nothing. Each country met all five of the other union, from both sides. Small maps are Wadden Sea, Nile Delta and White Sea, big ones Northern Fjords, Storm Coast, Great Delta and Salt Coast. In brackets: the matches behind each number.

| Country | Hard, big maps (80) | Hard, small maps (60) | Medium, big maps (80) | Medium, small maps (60) |
| --- | --- | --- | --- | --- |
| United States | 44% | 53% | **38%** | 53% |
| France | 51% | 45% | **65%** | 40% |
| Germany | **38%** | 52% | 43% | 57% |
| Pakistan | 47% | **32%** | 47% | 48% |
| Ukraine | 46% | 47% | 54% | 53% |
| Russia | 59% | **62%** | 48% | 43% |
| China | **62%** | 57% | 58% | 57% |
| Egypt | **38%** | 48% | 59% | **30%** |
| North Korea | **68%** | 52% | 48% | **62%** |
| Iran | 46% | 53% | 41% | 57% |

All four are one count on fresh matches (seeds from 720000), matches with an end only. The mean distance from 50% is 8.1 on Hard and 7.1 on Medium on the big maps, 5.7 and 7.8 on the small ones. With 0.32 it was 7.0 and 6.6, and 7.8 and 5.9.

On Easy and Admiral, small maps only, 60 matches for each: all between 38% and 60% on Easy, and between 32% (North Korea) and 60% on Admiral.

**The big maps were counted again on December 31, 2026.** The game puts two players on neighbouring places from a list of pairs (`src/Rules/UsualSeats.cs`), and four in a row. The first counts had them as far apart as possible, because the match tool did that. Now both take the same list, and the unions change places between the two matches of each pair. The self-test (`starts`) holds the usual match of the menu against the one of the tool, field by field. The word `apart` brings the old places back.

By chance alone a number can be 5.5 points off with 80 matches and 4.5 with 120, and twice that is possible. A match with no end after an hour counts for the side that was clearly ahead, and half for each when nobody was.

**The unions.** One against one on the big maps NATO wins 46% on Hard (153 of 336 with an end) and 49% on Medium (195 of 395). On the small ones it is 46% (137 of 300) and 50% (151 of 300). Two against two on the big maps, counted for 0.28 on Medium over all rows of places: 54% (255 of 475).

**Not as wished.** The wish is 47% to 57% for each country, and 19 of the 40 numbers are there; 30 are between 40% and 60%. What shows in more than one count: North Korea wins too often on Hard on the big maps (68% here; 69% and 57% in two counts with the Groundswell at 3,000). Egypt wins too seldom on Medium on the small ones (125 of 360 in five counts since 0.31, 35%), and with cheaper buildings it was still 18 of 60. Ukraine on Medium on the big maps won 63% to 76% in five counts on January 1 and 54% here, so it is open whether she is still too strong there. Not counted: Easy and Admiral on the big maps, and teams of four.

**What moved them for 0.33, on January 1, 2027.** NATO won only 73 of 191 on Great Delta, and lost there early. The reason was the Groundswell: in matches that ended between minute 10 and 20 it destroyed twelve times what it lost there, and seven times on the other big maps, because the river brings it near the bases. At 3,000 instead of 2,400 NATO won 43 of 92 there on Hard, and 341 of 692 (49%) on Hard on all big maps in two counts, but China fell to 39% on Medium (74 of 192); with the price at 2,700 she had 59 of 120, so it costs 2,700 now, and NATO won 77 of 187 on Great Delta. Less damage for its guns did less than the price. The Refractor (1,100, was 1,300) and the Chameleon (1,000, was 1,150) were hardly worth their money; now computers on Hard on the big maps build about twice as many Refractors and one and a half times as many Chameleons, and both destroy more for what they cost. China fell to 34% on Medium on the small maps (61 of 178) while the Groundswell was hardly built there, so her extractors pay in full again (98% before), and Egypt's buildings cost 97% (99% before).

**What moved them on January 2, 2027.** On Hard on the eight coasts that a player can choose NATO won 580 of 1,044, Russia 37 % and the United States 63 %: the Soviet side had a quarter less army at minute 5. Now the Mule costs 765 and a Gold Crawler carries 750, with small steps for Russia, Egypt and Iran. NATO won 376 of 716, and each country 42 to 56 %. The whole count: [abilities.md](abilities.md#balance-at-the-end).

**What was tried for Ukraine.** On Medium on the big maps she won 179 of 279. Two other rows of habits gave 80 of 120 and 78 of 117 against 82 of 119, so habits are not the reason. The Steppe Raider destroyed 149 for each 100 paid there and 79 on Hard, but at 760 instead of 640 she still won 73 of 116, which is no clear difference, so it stays at 640. With less pay from her extractors as well (104%) she had 61 of 100 there and fell to 18 of 62 on Hard.

**What was tried for North Korea on January 1, 2027.** On Hard on the big maps it won 316 of 454 (70%). It is not its habits: with the whole row of Russia it won 73 of 101, and seven changes of single habits gave 63% to 72%. It is not its faster boats (without them 143 of 211), not the Ash Storm (69 of 104 when it does no harm), and not the Sea Tigers (66 of 86 with the Mule in their place). Without the Leaf Nets it won 123 of 205 (60%), but nets with half the first shot, or seen from 45 m, changed nothing. What its extractors pay does move it: 98%, with less speed for the boats, gave 61%, but then the small maps fell to 40% and Medium to 46%. With 97% and cheaper buildings (95%) both effects were gone. So nothing was changed: three of its four numbers are near the middle, and every cure for the fourth spoils them.

**What moved them on December 31.** Ukraine won 23% on Hard on the big maps because her computers bought the Wagon Fort from the first minutes on, and it destroyed 45 for each 100 that it lost. Since it needs the Radar Uplink it comes when it is of use: that alone brought 43%. No habit of her computer helped. Germany won 37% there; more pay from the extractors helped, habits did not. What extractors pay is the surest number of all: for Ukraine 9% less meant 12 points less. Then the fast vehicles became weaker against buildings (Skiff Lancer 45%, Mule 50%, Steppe Raider 70%), because seven Skiff Lancers took a main building in 11 seconds, quicker than tanks and artillery of the same price; now it stands 24 seconds and longer (`raid` of the match tool). Alone this cost NATO 8 points on Medium on the big maps. Dearer Black Ice, Noonday and Iron Zeppelin, which destroyed about three times their price, brought the unions together again.

**The numbers of 0.25 and 0.26 were another match.** They were counted with the normal sea from low water, without weather, places and wild land, because the match tool did that when nobody said otherwise. "All between 40% and 60% on Hard" was true there and is not true in the match that people play. Since then the usual match stands in one place (`src/Rules/UsualMatch.cs`), and `armies`, `countries` and `characters` of the match tool play it by themselves; `armies` and `countries` say so in their first line.

**What moved them on December 30,** in the match with the normal sea. Most of it on the big maps was no number: since a Hard computer gathers its army before it attacks a single enemy, Germany, Iran and the unions came near the middle by themselves. Pakistan won 73% there because it waited long and then came with a very large army. Ukraine won 35% because the Wagon Fort and the Wind Rider lost more than they destroyed; her habits made no difference there, but on the small maps they did. What moved nothing that one could measure: the size of the first army of Iran, weaker missiles for the Lammergeier, more aircraft for Germany.

**What moved them on December 29.** Egypt won 18% on the big maps (of about 60 matches), and its computers put a tenth of their money into the Sun Chariot, which destroyed 58 for each 100 that it lost; now it is about 88. The Wind Rider of Ukraine went from 33 to about 65. Dearer or weaker late units did not bring the United States down on the big maps, only on Wadden Sea. There the habits count: with one more drone at the start the United States win 41%, without it 52%. Iran wins 59% without her character and 72% with it, and no single habit is the reason.

**What decides where.** Wadden Sea is decided in the opening: the price of the extractor, the Mule, the Skiff and the Hammerhead move it by 4 to 5 points each, and late units not at all. On the big maps both unions are equal for twelve minutes, and then the army that lasts longer grows. Upgrades come late, so they move only the big maps. `armies` of the match tool plays there, and `trace` shows where the two part.

Where the ideas come from: Egypt's engineers opened the sand wall at the Suez Canal in 1973 with water pumps and laid 25 bridges, and the High Dam at Aswan was begun in 1960. Pakistan has one of the oldest salt mines in the world, at Khewra, so its engineers know brine, and its summer brings the monsoon; the markhor is its national animal. Ukraine's steppe was always a land of fast riders, and the sunflower is its flower. North Korea guards two long coasts with many small, fast boats; the Siberian tiger is a symbol of all Korea, and Paektu, the volcano on its northern border, threw out one of the largest ash clouds of the last two thousand years around the year 946. Iran's navy relies on swarms of small boats. Russia tested the largest bomb ever in October 1961.

## Special units

Each country has one unit that nobody else has. It is a row in `data/game/units.csv` with the id of the country as its army. When it has the same role as a unit of the union and moves in the same way, the country has it instead (`Catalogue.InsteadOf`); otherwise it comes on top.

| Country | Unit | What is special | What helps against it |
| --- | --- | --- | --- |
| **United States** | **Ghost Bomber,** instead of the Nightjar | Seen only from 38 m, or when it has just dropped its bombs. Two drones fly beside it | Anti-air right beside the target |
| **France** | **Gun Truck** | Three guided shells over 100 m | Whoever gets close. It has to stand to fire and needs somebody who sees for it |
| **Germany** | **Panther,** instead of the Halberd | The best tank in a duel. Shoots down the first missile or rocket that would hit it, the next one 9 seconds later | Two missile teams at once, and numbers |
| **Pakistan** | **Markhor** | Missiles against aircraft, and a laser that stops one missile, rocket or drone near it every 4 seconds | Tanks and shells: it cannot hit the ground |
| **Ukraine** | **Steppe Raider** | A pickup with two guided missiles over 58 m that repairs itself | Rifles, turrets, and the sea |
| **Russia** | **Furnace** | Eight rockets of fire at 50 m burn out everything in cover | Whoever reaches further |
| **China** | **Carrier Hunter** | One hypersonic missile over 135 m against ships and tanks | It needs somebody who sees the target, and 12 seconds to load |
| **Egypt** | **Crossing Rig** | Floating engineers. Tanks within 17 m of it ride out the Flood on its floats while nobody orders it away | Destroy the rig: the tanks beside it drown |
| **North Korea** | **Sea Tigers,** instead of the Mule | A stealth boat, seen only from 50 m or when it has fired. Its charges break buildings and ships | An open fight |
| **Iran** | **Drone Truck** | Four small drones dive at one target 88 m away, over cliffs and houses | Lasers, and whoever gets close |

Since the big arsenal each country also has **a defence of its own**, which comes on top of those of its union. [arsenal.md](arsenal.md) says what each is for, and [armies.md](armies.md) has the numbers.

| Country | Defence | Country | Defence |
| --- | --- | --- | --- |
| United States | Pulse Array: switches machines off | Russia | Winter Tower: slows, freezes |
| France | Vanishing Gun: hides under the ground | China | Firework Battery: rockets for sky and ground |
| Germany | Iron Watch: four guns, stops missiles | Egypt | Pharos: a burning mirror that sees very far |
| Pakistan | Crystal Spire: slows, pays hits back | North Korea | Tunnel Gun: two of them are joined |
| Ukraine | Windmill Coil: lightning, makes its own power | Iran | Falcon Loft: drones that come home |

And **a warrior of its own,** a soldier or two who can do what nobody else can.

| Country | Warrior | Country | Warrior |
| --- | --- | --- | --- |
| United States | Exo Ranger: walking armour that leaps over cliffs | Russia | Frost Walker: walks over the sea, freezes |
| France | Blade Dancer: a fencer with a blade of light | China | Thunder Drummer: all near him are faster |
| Germany | Shield Bearer: covers who walks behind him | Egypt | Sand Conjurer: a storm that hides an army |
| Pakistan | Summit Guard: climbs, and marks targets | North Korea | Mole: comes up behind the lines |
| Ukraine | Wind Rider: throws charges from an electric bike | Iran | Falconer: a robot falcon that calls enemy drones |

And **a vehicle of its own** on top of the three of its union.

| Country | Vehicle | Country | Vehicle |
| --- | --- | --- | --- |
| United States | Longhorn: a rail gun through everything in a line | Russia | Icebreaker: a road of ice over low ground |
| France | Cuirassier: six wheels and a second magazine | China | Clay Guard: three robots of fired clay |
| Germany | Workshop Walker: repairs in battle, puts up a gun | Egypt | Sun Chariot: draws a line of fire behind it |
| Pakistan | Indus: a heavy tank that swims | North Korea | Turtle: closed nearly safe, opens to throw flames |
| Ukraine | Wagon Fort: wagons that join their armour | Iran | Mirror Tank: throws light and lightning back |

And **a ship of its own** on top of those of its union.

| Country | Ship | Country | Ship |
| --- | --- | --- | --- |
| United States | Beeline: one shot through everything in a line | Russia | Black Ice: freezes ships near it |
| France | Ricochet: sails on wings, over torpedoes | China | Ninelink: breaks into three ships |
| Germany | Seawall: a dome at sea | Egypt | Noonday: a burning mirror |
| Pakistan | Saltkeep: a fort that sits on the flats | North Korea | Night Net: lays snares |
| Ukraine | Hearthlight: repairs ships, powers a base | Iran | Lenj: makes small boats |

The warriors are heroes of the stage, of the workshop and of the mountains, none of them of a religion or of a real army. The magicians are entertainers.

**The parts they are made of** are traits that any unit can have: `shield=SECONDS` (stops one missile, then recharges), `guards=METRES` (does that for everybody near it), `stealth=METRES`, `mends=N` and `carries=METRES`. The models come from `tools/models/special.py`, `tools/models/trucks.py` and `tools/models/stealth.py`.

**Air defence against a strike.** In the last moment before a missile hits, each Skyguard Battery and armed ship that reaches the target has a chance of 9% to stop it, and each Markhor 35%, together never more than 70%. That holds for the nuclear missile and the Force de Frappe. Against the many rockets of the Dragon Rain each gun is half as good. Rods from orbit are too fast.

## Weapons of today and tomorrow

Every new kind of weapon needs an answer, or it only makes the rest useless. Both unions get each kind, in their own style, and the tide and the environments touch them as well.

| Kind | What it does in the game | What helps against it | NATO style | Soviet style |
| --- | --- | --- | --- | --- |
| **Scout drones** | Cheap eyes on a hidden map | Jamming, any gun that can shoot up | Quiet, see far | Many, short-lived |
| **Attack drones** | Fly around cover and hit the weak roof of a tank | Lasers, microwaves, jamming, trees and houses | Few, clever, reusable | Swarms, one way |
| **Drone wingmen** | Fly beside a jet and take the hit for it | Shoot the jet first | Standard on fighters | Bombers launch them |
| **Lasers** | Shoot down drones and rockets, one after another, for almost nothing | Fog, dust and rain weaken them, and swarms overwhelm them | Mounted on many units | Few, large, on buildings |
| **Microwave guns** | Switch off a whole swarm at once, for a moment also tanks | Short range, slow to charge | Vehicle | Building |
| **Active protection** | A tank shoots down the first missile that comes | Two quick shots, or plain old shells | Best tanks | Heavy tanks, as armour that explodes outwards |
| **Jamming** | Drones fall, radar goes blind, missiles miss | Find the jammer: it shines on every radar | Aircraft | Trucks |
| **Hypersonic missiles** | Too fast to shoot down, hit hard | Somebody must see the target: stay hidden, keep moving | From aircraft | From trucks |
| **Railguns** | Very far, straight, through armour | Needs power and time to charge | Ships and defences | Heavy vehicles |
| **Robots on the ground** | Carry, clear mines, fight without a crew | Jamming stops them | Wheels and legs | Small tanks |
| **Stealth** | Not seen until it attacks | Drones and infantry close by, and tracks in snow and sand | Aircraft, boats | Smoke, decoys, white and sand paint |
| **Hackers** | The spy of the 2030s: steals money, blacks out a base, or takes over a drone | Guard your buildings, own hackers | From far, slowly | From near, quickly |

**The classics stay.** Tanks, guns, rifles, battleships, bombers and submarines carry every battle. New weapons change how you use them; they never replace them. An army of only drones must lose against a mixed one.

**Order:** scout drones, attack drones, lasers and jamming come first, because they belong together and suit the hidden map. Then active protection, wingmen and hypersonic missiles, then railguns, ground robots, microwave guns and hackers.

**How they look:** clean and believable, as an engineer of 2035 would build them, in the colours of their country. The models we have (white enamel with energy guns, riveted iron with rockets) fit as the start, and their old-fashioned parts are changed step by step.

What is real today: drones, jamming and active protection are in daily use. Lasers against drones are being tested and first delivered. Russia and China have hypersonic missiles in service, others follow in the late 2020s. Drone wingmen are flying as prototypes. Railguns on vehicles and large armed robots are still a guess for the 2030s.

## Equal, but different

- **The same budget.** Bonus and special unit together are worth 7 points, as in the old country design. If a country wins more than 53% or less than 47% of 200 bot matches against the average of its union, it is changed.
- **Lesson from Red Alert 2,** which gave each country one special thing: some were always taken and some never, because they repeated what the shared army could do. So each special must open a plan nobody else has, and each must have a clear counter.
- **The tide is part of it.** Egypt loves Rising, France needs deep water, the Monsoon wants Flood, and the steppe raiders want Ebb. Every country has one phase in which it shines and one in which it must be careful.

## Weapons of mass destruction

What the research showed: Red Alert 2, Red Alert 3 and Generals all announce such a weapon when it is built, show its place, and run a public countdown (about 6 minutes in Red Alert 3, 10 in Red Alert 2). That countdown is the fun: the whole map must act. Two mistakes to avoid: in Red Alert 3 the price was too high at first and was later halved, and in Generals one side's weapon destroyed about twice as many targets as the others in a community test.

There are two kinds:

1. **The nuclear missile,** which every country can build. It is the same for all ten, so it never decides which country is stronger.
2. **The national weapon,** one for each country, all different (the table below).

**The nuclear missile.** A silo opens, the missile climbs out of sight, and it falls on the place you chose.

- One very hot blast: everything near the middle is destroyed, except that a healthy command structure survives, badly damaged. The damage falls off towards the edge.
- **Fallout** stays on the ground for a minute. It hurts infantry most and vehicles less, and shows as a glowing area that everybody can see.
- **The sea washes it away.** When a Flood covers the place, the fallout is gone at once. On high ground it stays the full time. So a strike just before Rising is short, and one at the start of Ebb closes the flats for most of it.
- **What helps against it:** leave when the siren sounds, spread the base out, shoot the missile down on its way (the Markhor and heavy air defence can, but not always), or destroy or black out the silo before it is ready.
- It must not make the national weapons pointless: the missile is the strongest against buildings that stand close together, and weaker against armies that can move.

**How it is in the game.** `data/game/powers.csv` has a row for each weapon, `Power.cs` explains the columns, `Match.Powers.cs` lets them work and `PowerMind.cs` is how the computer thinks about them. Eleven weapons are made of seven parts: hits at fixed places, shells and a beam that the player steers, bolts, a wave, a storm and a swarm. Both weapons of a player share one charge: when it is full he chooses which one to use. No weapon takes the last fifth of a command building.

**How it is drawn.** `StrikeView.cs` shows the red area (`TargetArea.cs`: circles, a line, or a way with arrows) and gives each strike a look of its own, a `StrikeLook`. The buildings of Russia, China, Egypt, North Korea and Iran come from `tools/blender/models/soviet_weapons.py`, those of the United States, France, Germany and Pakistan from `tools/blender/models/nato_weapons.py`, and the Sunflower Array from `tools/blender/models/nato.py`. The light of these four is low while they charge, bright when they are ready, and beats while they strike (`Surge` in `BuildingModels.cs`).

| Look | Weapon | What you see |
| --- | --- | --- |
| `MissileStrike.cs` | Nuclear missile, Force de Frappe | Missiles climb out of the silo or out of the back of the submarine, fall, and light nuclear blasts |
| `BomberStrike.cs` | Tsar Bomb | A bomber with eight airscrews crosses the map, and a bomb sinks on its parachute. Shot down, it burns and falls |
| `RodStrike.cs` | Hammer from Orbit | A blue pointer draws the line, then rods white with heat fall and stick in the ground |
| `GunStrike.cs` | Thunder Gun | The gun turns after your mouse, kicks back, and each shot is a blue line across the sky |
| `SunStrike.cs` | Sunflower | Thin rays stand in a ring like petals and close, then one beam burns a trail. Over water there is steam |
| `LightningStrike.cs` | Monsoon | Black clouds gather and turn, rain falls, lightning forks to the ground |
| `RocketStrike.cs` | Dragon Rain | The spines rise from the back of a dragon and fly off, and sixty rockets come down |
| `WaveStrike.cs` | High Dam | The gate goes up, the sea swells, a wall of water runs over the lowland |
| `AshStrike.cs` | Ash Storm | A turning wall of dark ash, as high as a tower |
| `SwarmStrike.cs` | Thousand Wings | A flock of drones flies over, circles, and dives |

The self-test aims and launches every one of them with the mouse (`--only=weapons-nato`, `--only=weapons-soviet`, or `--only=high-dam` for one). `--showcase=FOLDER --only=strike --weapon=ID --ages=14.5,18` takes pictures.

**How you aim.** One click for a place. A line or a way is drawn: press at the beginning and let go at the end, or click twice. A right-click takes the last click back. The small map takes clicks too. A beam and the shells of the Thunder Gun follow your mouse until they end; a right-click or Esc lets them go, and the key for the weapon takes them up again. A wave always begins in the sea nearest to the first click, and ground that is too high for it is pale in the red area.

**How strong they are.** `powers 16` of the match tool lets each weapon strike real bases that two computers have grown in 14 minutes, and counts what the enemy loses. On December 24, 2026, with the eight-minute tide and the Soviet army, all ten national weapons lay between 91% and 110% of their average (24 matches), and the nuclear missile at 119%, which is fine, because everybody has it.

Rules for both kinds:

- One silo and one national weapon per player, each 3,500 and a lot of power. First charge 5 minutes, then 6 minutes. In the usual match the first strike also waits until the first high water after the start is over (minute 19 on large coasts, see [sea-power.md](sea-power.md)). The two never charge at the same time, so owning both gives a choice, not double fire. Too little power stops the countdown.
- Everybody hears the siren, sees the building and the countdown, and gets at least 10 seconds of warning with the target area on the map. On a hidden map, the building shows as soon as it is finished.
- It never destroys a healthy command structure alone.
- **Equal strength is measured, not guessed.** A test base and a test army stand on a map, each weapon strikes at its best, and the value destroyed must be within 10% of the average. Weapons that need aim or the right tide may score a little more, and easy ones a little less.
- Each has its own counter: scatter, move out of the line, shoot it down, stay out of the lowland, wait inside.
- **The player decides before each match.** The match set-up has a choice, "Weapons of mass destruction": **all**, **no nuclear missiles** (no silos, only the national weapons, the French and Russian ones included), or **none**. It stands next to "The land: Hidden / Known" and remembers the last choice. What is not allowed cannot be built by anybody, the computer included, and does not show in the build menu. Every country stays equally strong in all three, and bot matches test all three.

| Weapon | Shape of the damage | What helps against it |
| --- | --- | --- |
| **Nuclear missile** (every country) | One big circle, and fallout until the sea washes it away | Evacuate, spread out, shoot it down |
| Hammer from Orbit | A thin line | Do not build in rows |
| Force de Frappe | Three smaller nuclear blasts, no fallout | Hunt the submarine |
| Thunder Gun | Twelve small hits over 20 seconds | Keep moving, or destroy the gun: it has to stand until its last shot |
| Sunflower | A beam that follows your hand | Scatter to all sides |
| Monsoon | Random strikes in a wide circle | Few, sturdy things; stay on land |
| Tsar Bomb | A bomb dropped by a slow, giant aircraft: the biggest circle of all | The longest warning: evacuate, or shoot the aircraft down |
| Dragon Rain | Many small hits, very wide | Shields and repairs |
| High Dam | A wave over all lowland in its path | High ground |
| Ash Storm | A slow moving storm | Drive out sideways |
| Thousand Wings | Many small hunters | Air defence |

## Respect

Real countries deserve care, also in a game with a wink.

- Every country is strong, clever and proud. Nobody is the villain, and jokes are about the hammy commanders, never about a people.
- No real people, living or dead. No religion. No ongoing war as a story, and no real massacre or terror attack.
- Nuclear weapons look terrible and end in silence, not in cheers. No chemical or biological weapons.
- Flags, building styles, paint and place names are done correctly. Voices have a light touch, not a caricature.

**Flags.** All ten are the flags of today, so that everybody recognises them. The drawings are in the public domain, from [country-flags](https://github.com/hampusborgos/country-flags), which takes them from Wikimedia Commons and checks them against the law of each country. `tools/flags.gd` makes the files. A flag is always whole and in its own proportions, never mirrored, turned or cropped, and it reads correctly from both sides. The Iranian flag carries sacred words. So flags fly on poles only: they are never painted on vehicles, on the ground or on anything that burns, and a flag is gone before its building falls.

**Paint.** Each country has a coat of its own on hulls and walls: greys for the United States, green, brown and black for France, grey-green with rust-red dabs for Germany, stone with brown and green for Pakistan, small squares of green and straw for Ukraine, snow and splinters for Russia, olive squares for China, sand with broad brown bands for Egypt, olive-brown with tiger stripes for North Korea, and grey-green squares for Iran. The marks on top of it say whose side it is on, not which country: plain blue is yours, red with dark bars is the enemy's. The bars are the second sign for players who do not tell red from blue, and on the small map enemies are diamonds.

**Russia and the Soviet Union.** Russia leads the Soviet Union in this world, but it plays under its own white, blue and red flag, as the other nine play under theirs. The hammer and sickle does not appear: several countries forbid it by law, many people in them suffered under it, and four of the five countries on that side never had it on their flag. The union shows itself as an alliance, by the words "Soviet Union" and a plain red badge with a gold star, as NATO does by its name and a blue badge. NATO's own emblem is protected, so we do not copy it either.

**Ukraine, Russia and North Korea** are at war in our world today. The game never speaks of that war: no map, unit, weapon or spoken line points to it.

## What is still open

- Whether the crew voices fit their countries: only a person who listens can say that. They speak English; real languages need a test. Pakistan, North Korea and Ukraine have the crews of the countries that they replaced, with five new lines.
- Bridges that Egypt's engineers lay, ramps that they cut into cliffs, and commandos that board ships: ideas for later.
