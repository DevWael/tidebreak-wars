# The armies as they are in the game

This page is written by `tools/army_page.py` from the tables in `data/game`, so it always says what the game does. Change the tables, not this page.
Each unit has one job, one ability (F) and a clear counter, and the sea matters to every one of them.

## NATO

### Infantry

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Riflemen** | 200 | 7 s | 375 infantry | 4 m/s | 70 m | Barracks | — |
| **Missile Team** | 350 | 10 s | 250 infantry | 3.6 m/s | 70 m | Barracks | — |
| **Engineers** | 500 | 10 s | 160 infantry | 3.6 m/s | 40 m | Barracks | — |
| **Hacker** | 450 | 11 s | 140 infantry | 3.8 m/s | 80 m | Barracks | Radar Uplink |
| **Longshot** | 450 | 11 s | 130 infantry | 3.6 m/s | 105 m | Barracks | Radar Uplink |
| **Sky Trooper** | 500 | 11 s | 420 infantry | 4.2 m/s | 80 m | Barracks | — |
| **Illusionist** | 550 | 12 s | 170 infantry | 3.8 m/s | 70 m | Barracks | Radar Uplink |

- **Riflemen.** Cheap infantry. Beats other infantry and light vehicles, holds ground, shoots at drones.
  - Assault rifles: 14 bullet every 0.6 s, 45 m. Damage a second: 23 to infantry, 14 to light vehicles, 6 to tanks, 6 to ships, 23 to aircraft.
  - F, Dig In: Takes half the damage and cannot move.
  - Beware: Tanks that drive over them, and shells.
  - Ebb: Walks over the flats and digs in there. Flood: Swims, slowly and without weapons. It leaves the flats in time when it has nothing to do.
- **Missile Team.** Beats tanks and ships from a little further than they can shoot.
  - Guided rockets: 110 ap every 3.5 s, 60 m. Damage a second: 8 to infantry, 31 to light vehicles, 31 to tanks, 31 to ships.
  - F, Quick Load: Reloads twice as fast for 7 seconds.
  - Beware: Rifles, and tanks that get too close.
  - Ebb: Waits where tanks have to pass. Flood: From the shore it hits ships that come over the flats.
- **Engineers.** Takes enemy buildings that are half destroyed, and repairs buildings, vehicles and ships.
  - F, Field Workshop: Repairs everything near for 8 seconds.
  - Beware: Everybody. It has no weapon.
  - Ebb: Can walk to extractors on the flats and take them. Flood: Swims, and can take what stands in the water on legs.
- **Hacker.** Breaks into enemy buildings from 75 m away. After 4 seconds the building stands still for 15 seconds: turrets are silent, power is gone, and an extractor pays you.
  - F, Cover Tracks: The link cannot be traced for 10 s.
  - Beware: One hit cuts the link, and the link shows where the hacker is. A Hush beside a building keeps hackers out.
  - Ebb: Walks over the flats and opens the way through turrets for the tanks. Flood: Swims, but cannot hack then. From the shore it stops yards and what stands on legs.
- **Longshot.** A sniper. One shot, one soldier, from 105 m. Nobody sees him from further than 20 m while he lies still.
  - Long rifle: 140 bullet every 3 s, 105 m. Damage a second: 47 to infantry, 28 to light vehicles, 47 to aircraft.
  - Beware: Vehicles, which he cannot hurt, and scouts that look for him.
  - Ebb: Lies on a dune and holds the flats against soldiers. Flood: Swims badly like all soldiers. High ground over the shore is his place.
- **Sky Trooper.** Soldiers with jet packs. They jump up to 42 m by themselves when that is shorter: over cliffs, walls, buildings and water.
  - Lance carbines: 44 energy every 0.9 s, 42 m. Damage a second: 37 to infantry, 49 to light vehicles, 61 to tanks, 49 to ships, 37 to aircraft.
  - Beware: Rifles and anti-air while they fly. After a jump the packs load for 8 seconds.
  - Ebb: Walk like others, and come over the cliff where nobody waits. Flood: Jump over channels that stop everybody else.
- **Illusionist.** A stage magician with projectors. Makes three copies of the best units around him: they look real, draw fire and hurt nobody.
  - F, Curtain Up: Makes three copies of the units around for 25 seconds.
  - Beware: One hit ends a copy, and a drone on a sweep ends all of them. He has no weapon.
  - Ebb: Makes an attack over the flats look twice as large. Flood: His copies of tanks drown nobody: they are gone before.

### Vehicles

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Halberd** | 1,100 | 16 s | 1,200 heavy | 6.5 m/s | 85 m | War Hangar | Radar Uplink |
| **Skiff Lancer** | 700 | 10 s | 420 light | 13 m/s | 100 m | War Hangar or Naval Yard | — |
| **Lightkeeper** | 850 | 13 s | 520 light | 9 m/s | 90 m | War Hangar | Radar Uplink |
| **Chameleon** | 1,150 | 16 s | 1,000 heavy | 6.6 m/s | 95 m | War Hangar | Radar Uplink |
| **Refractor** | 1,300 | 18 s | 620 light | 7 m/s | 90 m | War Hangar | Radar Uplink |
| **Strider** | 1,000 | 17 s | 900 light | 7 m/s | 105 m | War Hangar | Radar Uplink |

- **Halberd.** Main battle tank. Beats other tanks and light vehicles, and drives over infantry.
  - Lance cannon: 120 energy every 2.5 s, 55 m. Damage a second: 36 to infantry, 48 to light vehicles, 60 to tanks, 48 to ships.
  - F, Lock Down: +40% range but no movement.
  - Beware: Missile teams, ships out of its reach, and the sea.
  - Ebb: Its time. It crosses the flats and can lock down there for more reach. Flood: Drowns on the flats. It guards high ground.
- **Skiff Lancer.** Fast raider. Takes vents, finds salvage, hunts light vehicles and lone tanks in a pack.
  - Twin lance guns: 64 energy every 1.2 s, 50 m. Damage a second: 40 to infantry, 53 to light vehicles, 67 to tanks, 53 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Beware: Turrets, tanks at long range, rifles in numbers.
  - Ebb: Crosses the flats faster than anybody. Flood: Goes on over the water where tanks have to leave.
- **Lightkeeper.** Laser truck. Burns drones, and shoots missiles and rockets out of the air before they hit your units.
  - Defence laser: 22 energy every 0.25 s, 50 m. Damage a second: 66 to aircraft.
  - F, Overcharge: The laser works twice as fast for 6 seconds.
  - Beware: Tanks and guns: it cannot shoot at the ground. Many missiles at once come through, and jets fly too high.
  - Ebb: Drives with the tanks across the flats and keeps missiles off them. Flood: Has to leave the flats like every truck. On high ground it guards the base.
- **Chameleon.** A tank that looks like a tree, a rock or a wreck when it stands still for four seconds. Its first shot from there does 80% more.
  - Hidden cannon: 125 ap every 2.6 s, 56 m. Damage a second: 12 to infantry, 48 to light vehicles, 48 to tanks, 48 to ships.
  - Beware: Scouts, and soldiers who come nearer than 24 m. After a shot everybody sees it for a while.
  - Ebb: Stands on the flats like an old wreck and waits. Flood: Waits on the shore. It does not swim.
- **Refractor.** A long beam that breaks at the target and hits up to three more beside it. It has to stand to shoot.
  - Breaking beam: 150 energy every 3 s, 74 m. Damage a second: 38 to infantry, 50 to light vehicles, 62 to tanks, 50 to ships.
  - Beware: Anything that reaches it: its armour is thin. Mirrors throw the beam back.
  - Ebb: Burns a column that crosses the flats close together. Flood: Reaches ships and boats near the shore.
- **Strider.** Four long legs. It walks up cliffs, over walls of rock and through the Flood, and shoots at drones too.
  - Twin autocannons: 56 x 2 he every 1.4 s, 50 m. Damage a second: 80 to infantry, 60 to light vehicles, 40 to tanks, 60 to ships, 48 to aircraft.
  - Beware: Heavy tanks and missiles.
  - Ebb: Comes down the cliff where nobody waits. Flood: Walks through the sea while the tanks have to stay at home.

### Aircraft

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Gull Drone** | 250 | 6 s | 120 air | 20 m/s | 130 m | Barracks | — |
| **Kestrel** | 1,200 | 20 s | 600 air | 40 m/s | 100 m | Airfield | — |
| **Nightjar** | 1,500 | 24 s | 620 air | 36 m/s | 90 m | Airfield | — |
| **Shrike** | 650 | 11 s | 160 air | 17 m/s | 90 m | Airfield | — |
| **Hush** | 900 | 15 s | 320 air | 16 m/s | 90 m | Airfield | — |

- **Gull Drone.** Small scout drone. Sees far, over every cliff, and its full sweep finds who hides: submarines, stealth and soldiers in a wood.
  - F, Full Sweep: Sees half as far again and finds hidden units for 8 seconds.
  - Beware: Rifles, anti-air and fighters. It has no weapon.
  - Ebb: Finds vents and salvage on the dry flats. Flood: Follows ships where nobody else can.
- **Kestrel.** Fighter. Clears the sky of drones and bombers, and rises by itself when something comes near its field.
  - Air missiles: 95 ap every 0.9 s, 75 m. Damage a second: 106 to aircraft.
  - F, Afterburner: 60% faster for 5 seconds.
  - Beware: Skyguard batteries and ships. It cannot hit anything on the ground.
  - Ebb: The tide does not matter to it. It covers tanks on the flats. Flood: Keeps bombers away from the fleet.
- **Nightjar.** Bomber. Two heavy bombs for tanks, ships and buildings, then it flies home to load.
  - Guided bombs: 340 he every 0.9 s, 48 m, 7 m blast. Damage a second: 378 to infantry, 283 to light vehicles, 189 to tanks, 283 to ships.
  - F, Low Pass: The next bombs hit half as hard again but anti-air hits it more.
  - Beware: Fighters and anti-air. Alone it does not come back.
  - Ebb: Hits tanks that queue at a ramp. Flood: Hits what cannot leave: buildings, and ships before the water goes.
- **Shrike.** Attack drone. Its missiles dive on the weak roof of tanks, vehicles and ships, and most of them cannot shoot back.
  - Top-attack missile: 130 ap every 4 s, 45 m. Damage a second: 8 to infantry, 32 to light vehicles, 32 to tanks, 32 to ships.
  - F, Jink: Takes half the damage and flies faster for 5 seconds.
  - Beware: Riflemen, laser trucks, fighters, and jammers above all.
  - Ebb: Hunts tanks on the flats, where nothing hides them. Flood: The sea does not stop it, so it raids while the tanks stay at home.
- **Hush.** Jammer. Enemy drones near it fail and fall, and every second missile at your units misses.
  - F, Full Power: Jams half as far again for 8 seconds.
  - Beware: Everybody with a radar sees where it is. Fighters, Skyguards and rifles bring it down.
  - Ebb: Flies above the attack on the flats. Flood: Covers ships near the shore against missile teams.

### Ships

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Lamplighter** | 1,300 | 19 s | 1,500 hull | 8 m/s | 105 m | Naval Yard | Radar Uplink |
| **Moray** | 1,550 | 23 s | 1,400 hull | 8.4 m/s | 95 m | Naval Yard | Radar Uplink |

- **Lamplighter.** Frigate. Rules the coast and the harbour with a long gun, and hears submarines 40 m away.
  - 76 mm deck gun: 140 ap every 2 s, 70 m. Damage a second: 18 to infantry, 70 to light vehicles, 70 to tanks, 70 to ships.
  - Sea missiles: 60 x 2 ap every 2.5 s, 80 m. Damage a second: 48 to aircraft.
  - F, Sonar Ping: Finds hidden submarines and boats within 60 m for 8 seconds.
  - Beware: Missile teams on the shore, other ships, and falling water.
  - Ebb: Kept to deep water. On the sand it still fires but cannot move. Flood: Its time. It sails over the flats and shells the lowland.
- **Moray.** Hunter submarine. It hears other submarines from 55 m, stays hidden from sonar for longer than a Pike, and sinks ships and yards with homing torpedoes.
  - Homing torpedoes: 370 x 2 ap every 8 s, 66 m. Damage a second: 92 to ships.
  - F, Silent Running: Twice as hard to find for 10 seconds but slow and unarmed.
  - Beware: Everything on land. It has no gun. Scout drones on a sweep find it, and falling water lifts it up.
  - Ebb: Hides only in the deep channels. When the sea falls it goes there by itself. Flood: Its time. It slips over the flats ahead of the fleet and looks for submarines.

### Buildings

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Harbour Command** | 3,500 | 60 s | 5,000 heavy | — | 150 m | Harbour Command | War Hangar |
| **Fusion Plant** | 700 | 15 s | 1,600 heavy | — | 60 m | Harbour Command | — |
| **Brine Extractor** | 1,200 | 20 s | 1,500 heavy | — | 60 m | Harbour Command | — |
| **War Hangar** | 1,800 | 30 s | 3,000 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Naval Yard** | 1,600 | 30 s | 3,200 hull | — | 60 m | Harbour Command | Fusion Plant |
| **Radar Uplink** | 1,000 | 25 s | 1,800 heavy | — | 120 m | Harbour Command | War Hangar |
| **Barracks** | 500 | 15 s | 1,800 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Airfield** | 1,500 | 30 s | 2,400 heavy | — | 90 m | Harbour Command | Radar Uplink |

- **Harbour Command.** The heart of the base. Makes buildings and earns a little.
  - Beware: Engineers when it is nearly lost.
- **Fusion Plant.** Makes 50 power. Without enough power everything works at half speed and turrets are silent.
  - Beware: Anybody who gets near it: it is weak.
- **Brine Extractor.** Stands on a vent and earns 720 brine-fire a minute.
  - Beware: Raiders and engineers.
- **War Hangar.** Makes vehicles and repairs those that stand near it.
  - Beware: Engineers when it is half destroyed.
- **Naval Yard.** Makes ships and hovercraft and repairs them. Hears submarines 45 m away. Needs water that is deep at every tide.
  - Beware: Tanks on the shore at Ebb.
- **Radar Uplink.** Sees far and opens the next stage: tanks and ships.
  - Beware: Losing it stops what needs it.
- **Barracks.** Makes infantry and heals squads that stand near it.
  - Beware: Tanks at its door.
- **Airfield.** Makes jets. Three of them have a place here, where they land, load and are repaired.
  - Beware: Jets on the ground burn with it.

### Defences

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sentinel Turret** | 800 | 15 s | 1,600 heavy | — | 80 m | Harbour Command | Fusion Plant |
| **Skyguard Battery** | 900 | 15 s | 1,400 heavy | — | 110 m | Harbour Command | Barracks |
| **Lens Tower** | 1,100 | 18 s | 1,300 heavy | — | 90 m | Harbour Command | Radar Uplink |
| **Shield Dome** | 1,300 | 20 s | 1,500 heavy | — | 60 m | Harbour Command | Radar Uplink |
| **Harpoon Pier** | 1,000 | 16 s | 1,700 hull | — | 90 m | Harbour Command | Naval Yard |

- **Sentinel Turret.** Guards against tanks, ships and vehicles.
  - Twin lance: 180 energy every 2 s, 70 m. Damage a second: 68 to infantry, 90 to light vehicles, 112 to tanks, 90 to ships.
  - Beware: Too little power, and squads of infantry.
- **Skyguard Battery.** Shoots down jets and drones. Four missiles at a time.
  - Skyguard missiles: 50 x 4 ap every 3 s, 95 m. Damage a second: 67 to aircraft.
  - Beware: It cannot hit anything on the ground.
- **Lens Tower.** A beam of light that splits: it burns one target and three more beside it. Each Lens Tower near it makes it a fifth stronger.
  - Lens beam: 150 energy every 2.4 s, 78 m. Damage a second: 47 to infantry, 62 to light vehicles, 78 to tanks, 62 to ships.
  - Beware: Artillery and ships that reach further, and a loss of power.
  - Ebb: Tanks come close together over the flats: its best moment. Flood: Reaches ships near the shore, but less far than the large ones shoot.
- **Shield Dome.** A dome of light, 30 m to each side, that swallows shells, rockets, missiles and bombs until it is empty. Then it charges for 50 seconds. Shots of light and lightning pass.
  - Beware: Whoever drives in under it, many shots at once, and a loss of power.
  - Ebb: Tanks can get in under it. Flood: Keeps the shells of ships off the shore while nobody can drive in.
- **Harpoon Pier.** Stands in the water on legs. Its harpoons break ships and submarines, and hold them where they are for a moment.
  - Harpoons: 250 ap every 4.5 s, 85 m. Damage a second: 56 to ships.
  - Beware: Tanks on the shore, hovercraft and aircraft. It only hits what sails.
  - Ebb: The water stays deep around it, but tanks reach the shore beside it. Flood: Its time. No fleet passes it unhurt.

## Soviet Union

### Infantry

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Conscripts** | 150 | 6 s | 300 infantry | 4 m/s | 65 m | Drill Hall | — |
| **Grenadiers** | 300 | 9 s | 270 infantry | 3.8 m/s | 65 m | Drill Hall | — |
| **Sappers** | 450 | 10 s | 180 infantry | 3.6 m/s | 40 m | Drill Hall | — |
| **Codebreaker** | 400 | 11 s | 150 infantry | 3.8 m/s | 75 m | Drill Hall | Tech Works |
| **Volt Trooper** | 550 | 11 s | 430 infantry | 3.4 m/s | 65 m | Drill Hall | — |
| **Stoker** | 400 | 9 s | 360 infantry | 3.8 m/s | 60 m | Drill Hall | — |
| **Mesmer** | 900 | 16 s | 190 infantry | 3.6 m/s | 75 m | Drill Hall | Tech Works |

- **Conscripts.** Cheap infantry, four in a squad. Holds ground in numbers and shoots at drones.
  - Assault rifles: 12 bullet every 0.6 s, 42 m. Damage a second: 20 to infantry, 12 to light vehicles, 5 to tanks, 5 to ships, 20 to aircraft.
  - F, Dig In: Takes half the damage and cannot move.
  - Beware: Tanks that drive over them, and shells.
  - Ebb: Walks over the flats and digs in there. Flood: Swims, slowly and without weapons.
- **Grenadiers.** Rocket grenades against tanks and buildings. Cheaper than missile teams, but the shots fly to a place and miss who drives on.
  - Rocket grenades: 130 ap every 3.4 s, 50 m, 1.8 m blast. Damage a second: 10 to infantry, 38 to light vehicles, 38 to tanks, 38 to ships.
  - F, Quick Load: Reloads twice as fast for 7 seconds.
  - Beware: Rifles, and anything that keeps moving.
  - Ebb: Waits where tanks have to pass. Flood: From the shore it hits ships that come close.
- **Sappers.** Takes enemy buildings that are half destroyed, and repairs buildings, vehicles and ships.
  - F, Field Workshop: Repairs everything near for 8 seconds.
  - Beware: Everybody. It has no weapon.
  - Ebb: Can walk to extractors on the flats and take them. Flood: Swims, and can take what stands in the water on legs.
- **Codebreaker.** Breaks into enemy buildings from 75 m away. After 4 seconds the building stands still for 15 seconds: turrets are silent, power is gone, and an extractor pays you.
  - F, Cover Tracks: The link cannot be traced for 10 s.
  - Beware: One hit cuts the link, and the link shows where the hacker is. A Static beside a building keeps hackers out.
  - Ebb: Walks over the flats and opens the way through turrets for the tanks. Flood: Swims, but cannot hack then. From the shore it stops yards and what stands on legs.
- **Volt Trooper.** A heavy suit with gloves of lightning. Stops a tank for a moment, charges Storm Coils beside him, and no tank drives over him.
  - Lightning: 95 energy every 2.4 s, 34 m. Damage a second: 30 to infantry, 40 to light vehicles, 49 to tanks, 40 to ships.
  - Beware: Rifles from afar and snipers. He is slow.
  - Ebb: Holds a ramp against tanks. Flood: Swims in a heavy suit: keep him on land.
- **Stoker.** Flame thrower. Burns soldiers out of woods, houses and trenches: cover does not help against him.
  - Flame thrower: 26 fire every 0.5 s, 24 m, 4.5 m blast. Damage a second: 78 to infantry, 39 to light vehicles, 18 to tanks, 21 to ships.
  - Beware: Everybody who keeps further away than 24 m.
  - Ebb: Clears the woods and houses at the shore. Flood: Useless in the water.
- **Mesmer.** A hypnotist from the variety theatre. In 3 seconds he takes over the best enemy crew within 55 m, and leads it as long as he lives and stays near.
  - Beware: Snipers. When he falls the crew is free at once. Drones and buildings do not listen to him.
  - Ebb: A tank that comes near over the flats may turn round. Flood: Calls ships near the shore.

### Vehicles

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Mule** | 760 | 11 s | 700 light | 11.2 m/s | 90 m | Foundry or Dry Dock | — |
| **Bulwark** | 1,250 | 18 s | 1,850 heavy | 5.6 m/s | 80 m | Foundry | Tech Works |
| **Thunderhead** | 1,300 | 19 s | 700 light | 7 m/s | 75 m | Foundry | Tech Works |
| **Static** | 800 | 13 s | 520 light | 8 m/s | 80 m | Foundry | Tech Works |
| **Coil Crawler** | 1,250 | 18 s | 1,500 heavy | 5.6 m/s | 75 m | Foundry | Tech Works |
| **Colossus** | 4,400 | 50 s | 6,500 heavy | 3.6 m/s | 100 m | Foundry | Tech Works |
| **Magnet Crane** | 1,100 | 17 s | 1,300 heavy | 5.4 m/s | 80 m | Foundry | Tech Works |

- **Mule.** Amphibious raider with an automatic gun. Slower than a Skiff Lancer, but tougher, and it can shoot at drones.
  - 30 mm autocannon: 37 he every 0.5 s, 46 m. Damage a second: 74 to infantry, 56 to light vehicles, 37 to tanks, 56 to ships, 44 to aircraft.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Beware: Tanks and turrets.
  - Ebb: Takes vents and salvage on the flats. Flood: Swims on where tanks have to leave.
- **Bulwark.** Heavy tank with two guns. The toughest thing on tracks, and slow. Drives over infantry.
  - Twin 125 mm guns: 104 x 2 ap every 3.2 s, 52 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - F, Ram Speed: 70% faster and tougher for 4 seconds.
  - Beware: Missile teams, attack drones, and the sea.
  - Ebb: Its time. Nothing on the flats stops it head-on. Flood: Drowns on the flats, and it is slow to get away. Turn back early.
- **Thunderhead.** Rocket truck. Twelve rockets over 115 metres on everything in a circle: buildings, soldiers, parked tanks.
  - Rocket battery: 62 x 12 he every 10 s, 38 to 115 m, 5 m blast. Damage a second: 74 to infantry, 56 to light vehicles, 37 to tanks, 56 to ships.
  - F, Rapid Salvo: Loads twice as fast for 10 seconds.
  - Beware: Anybody who gets close, and lasers. It has to stand to fire, and needs somebody else's eyes.
  - Ebb: Shells a base from the flats. Flood: Shells the lowland from high ground.
- **Static.** Jammer truck. Enemy drones near it fail and fall, and every second missile at your units misses.
  - F, Full Power: Jams half as far again for 8 seconds.
  - Beware: Everybody with a radar sees where it is. It has no weapon.
  - Ebb: Drives behind the tanks across the flats. Flood: Has to leave the flats. On high ground it guards the base.
- **Coil Crawler.** A tank with lightning in place of a gun. It jumps on to two more beside the target.
  - Lightning: 120 energy every 2.6 s, 46 m. Damage a second: 35 to infantry, 46 to light vehicles, 58 to tanks, 46 to ships.
  - Beware: Reach: its lightning goes 46 m far. Mirrors throw it back.
  - Ebb: Leads the others over the flats, into the middle of them. Flood: Stays on land and guards the shore.
- **Colossus.** A land battleship on four tracks, with guns against the ground and against aircraft. You can have only one at a time.
  - Three 180 mm guns: 190 x 3 ap every 4.2 s, 70 m, 3 m blast. Damage a second: 34 to infantry, 136 to light vehicles, 136 to tanks, 136 to ships.
  - Six flak guns: 30 x 6 he every 1.4 s, 70 m. Damage a second: 77 to aircraft.
  - Beware: Bombs, many missiles at once, and the clock: it is slow.
  - Ebb: Let it set off as soon as the flats fall dry. It needs all of the Ebb. Flood: It drowns like every tank. Keep it on high ground.
- **Magnet Crane.** Pulls an enemy vehicle or ship to itself, over water and cliffs, and holds it for 8 seconds. Everybody hits it harder then.
  - Magnet: 60 ap every 14 s, 8 to 62 m. Damage a second: 4 to light vehicles, 4 to tanks, 4 to ships.
  - Beware: Soldiers, who do not stick to a magnet. Destroy the crane and what it holds is free.
  - Ebb: Pulls a tank out of a line on the flats. Flood: Pulls ships to the shore, in front of your guns.

### Aircraft

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sparrow Drone** | 120 | 4 s | 90 air | 22 m/s | 115 m | Drill Hall | — |
| **Hornets** | 380 | 8 s | 130 air | 18 m/s | 85 m | Airship Mast | — |
| **Iron Zeppelin** | 3,000 | 34 s | 2,900 air | 6 m/s | 100 m | Airship Mast | — |
| **Comet** | 1,500 | 22 s | 840 air | 33 m/s | 95 m | Airship Mast | — |

- **Sparrow Drone.** The cheapest eyes of the war. Flies for 100 seconds, then its battery is empty.
  - F, Full Sweep: Sees half as far again and finds hidden units for 8 seconds.
  - Beware: Rifles, anti-air, and the clock.
  - Ebb: Finds vents and salvage on the dry flats. Flood: Follows ships where nobody else can.
- **Hornets.** Four one-way drones. Each dives at a tank, a ship or a building and is gone.
  - Explosive charge: 170 ap every 1.2 s, 28 m, 2.5 m blast. Damage a second: 35 to infantry, 142 to light vehicles, 142 to tanks, 142 to ships.
  - F, Jink: Takes half the damage and flies faster for 5 seconds.
  - Beware: Riflemen, lasers and jammers. They do not come back.
  - Ebb: Finds tanks on the flats, where nothing hides them. Flood: Reaches ships and islands.
- **Iron Zeppelin.** Armoured airship. Slow, and it bombs everything near it by itself. Shot down, it crushes and burns what is below.
  - Bomb bay: 320 x 3 he every 6 s, 14 m, 12 m blast. Damage a second: 160 to infantry, 120 to light vehicles, 80 to tanks, 120 to ships.
  - F, Full Steam: Twice as fast for 6 seconds.
  - Beware: Fighters, Skyguards and frigates. It cannot run.
  - Ebb: Leads an attack over the flats. Flood: The sea does not matter to it. It goes for the base.
- **Comet.** Fighter. Tougher and slower than a Kestrel, with five heavy missiles. It guards the sky over the base and parks beside the Airship Mast.
  - Heavy air missiles: 150 ap every 1.3 s, 70 m. Damage a second: 115 to aircraft.
  - F, Head-On: Takes 40% less damage and loads faster for 5 seconds.
  - Beware: Skyguard batteries and frigates. A Kestrel flies circles around it, and it cannot hit anything on the ground.
  - Ebb: The tide does not matter to it. It keeps bombers and drones off tanks on the flats. Flood: Covers submarines and airships over the water.

### Ships

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Pike** | 1,150 | 18 s | 1,400 hull | 7.6 m/s | 95 m | Dry Dock | Tech Works |

- **Pike.** Submarine. Hides in water of 2.5 m and more, where nobody finds it from further than 15 m, and sinks ships with torpedoes. It comes up for its gun.
  - Torpedoes: 260 x 2 ap every 8 s, 62 m. Damage a second: 65 to ships.
  - Deck gun: 72 ap every 1.5 s, 64 m. Damage a second: 12 to infantry, 48 to light vehicles, 48 to tanks, 48 to ships.
  - F, Silent Running: Twice as hard to find for 10 seconds but slow and unarmed.
  - Beware: Frigates that listen, scout drones on a sweep, yards, and falling water, which lifts it up for everybody to see.
  - Ebb: Hides only in the deep channels. When the sea falls it goes there by itself. Flood: Its time. It hides over the flats as well and follows the fleet.

### Buildings

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Command Bastion** | 3,500 | 65 s | 6,000 heavy | — | 140 m | Command Bastion | Foundry |
| **Heat Plant** | 650 | 16 s | 2,000 heavy | — | 60 m | Command Bastion | — |
| **Extractor Bunker** | 1,250 | 22 s | 2,300 heavy | — | 60 m | Command Bastion | — |
| **Drill Hall** | 450 | 15 s | 2,200 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Foundry** | 1,750 | 32 s | 3,700 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Dry Dock** | 1,550 | 30 s | 3,500 hull | — | 60 m | Command Bastion | Heat Plant |
| **Tech Works** | 1,050 | 26 s | 2,400 heavy | — | 100 m | Command Bastion | Foundry |
| **Airship Mast** | 1,300 | 28 s | 2,400 heavy | — | 100 m | Command Bastion | Tech Works |

- **Command Bastion.** The heart of a Soviet base. Tougher than anything NATO builds. Makes buildings and earns a little.
  - Beware: Engineers when it is nearly lost.
- **Heat Plant.** Makes 50 power. Without enough power everything works at half speed.
  - Beware: Raiders at the back door.
- **Extractor Bunker.** Stands on a vent and earns 720 brine-fire a minute. Its thick walls hold longer than those of NATO.
  - Beware: Raiders and engineers.
- **Drill Hall.** Trains infantry and small drones, and heals squads that stand near it.
  - Beware: Tanks at its door.
- **Foundry.** Makes vehicles and repairs those that stand near it.
  - Beware: Engineers when it is half destroyed.
- **Dry Dock.** Makes ships and amphibious vehicles and repairs them. Needs water that is deep at every tide.
  - Beware: Tanks on the shore at Ebb.
- **Tech Works.** Opens the next stage: heavy tanks, rocket trucks, submarines and airships. Its instruments also find jammers.
  - Beware: Losing it stops what needs it.
- **Airship Mast.** Launches swarms of drones, fighters and the Iron Zeppelin. Two fighters have a place beside it, where they land, load and are repaired.
  - Beware: It is tall, and everybody sees it.

### Defences

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Pillbox** | 850 | 17 s | 2,300 heavy | — | 75 m | Command Bastion | Heat Plant |
| **Flak Tower** | 950 | 17 s | 1,700 heavy | — | 110 m | Command Bastion | Drill Hall |
| **Storm Coil** | 1,050 | 18 s | 1,500 heavy | — | 75 m | Command Bastion | Tech Works |
| **Siege Mortar** | 1,600 | 24 s | 1,300 heavy | — | 60 m | Command Bastion | Tech Works |
| **Fire Gate** | 600 | 10 s | 1,500 heavy | — | 50 m | Command Bastion | Drill Hall |

- **Pillbox.** A gun in thick concrete. Guards against tanks, ships and vehicles, and needs no power.
  - 88 mm gun: 150 ap every 2.2 s, 62 m. Damage a second: 17 to infantry, 68 to light vehicles, 68 to tanks, 68 to ships.
  - Beware: Rockets from further away than it can shoot.
- **Flak Tower.** Shoots down jets, drones and airships. It also stops a missile or a rocket near it every second.
  - Flak guns: 21 x 4 he every 1.2 s, 90 m. Damage a second: 42 to aircraft.
  - Beware: It cannot hit anything on the ground.
- **Storm Coil.** Lightning that jumps from one target to three more. Sappers beside it turn it by hand: more reach, and it works without power.
  - Lightning: 125 energy every 2.8 s, 62 m. Damage a second: 33 to infantry, 45 to light vehicles, 56 to tanks, 45 to ships.
  - Beware: Missiles and shells from further away, and single strong tanks.
  - Ebb: Whoever comes over the flats in a crowd is lost. Flood: Hits hovercraft and ships near the shore.
- **Siege Mortar.** Very heavy shells over 185 m. It is slow, and somebody else has to see the target for it.
  - 320 mm shells: 420 he every 11 s, 50 to 185 m, 9 m blast. Damage a second: 38 to infantry, 29 to light vehicles, 19 to tanks, 29 to ships.
  - Beware: Everything that gets nearer than 50 m, whatever is fast, and aircraft.
  - Ebb: Breaks up tanks that gather on the flats. Flood: Reaches ships that lie still.
- **Fire Gate.** A wall of flame, cheap and terrible. It burns everybody on a ramp or a road, soldiers first.
  - Jets of flame: 34 fire every 0.5 s, 26 m, 5 m blast. Damage a second: 102 to infantry, 51 to light vehicles, 24 to tanks, 27 to ships.
  - Beware: Anything that shoots from further away than 26 m.
  - Ebb: Belongs at the top of a ramp, where the tanks come up. Flood: Burns soldiers who swim ashore and hovercraft that land.

## Only one country has it

What a country has besides that of its union, or instead of it. Where a building is named, the one of its own union with the same task is meant.

### United States

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Ghost Bomber** | 1,550 | 27 s | 600 air | 36 m/s | 90 m | Airfield | — |
| **Pulse Array** | 900 | 18 s | 1,300 heavy | — | 85 m | Harbour Command | Radar Uplink |
| **Exo Ranger** | 650 | 13 s | 620 infantry | 4.6 m/s | 80 m | Barracks | Radar Uplink |
| **Longhorn** | 1,500 | 20 s | 950 heavy | 6.2 m/s | 95 m | War Hangar | Radar Uplink |

- **Ghost Bomber.** The own bomber of the United States, instead of the Nightjar. Enemies see it only from very near, or when it has dropped its bombs. Two drones fly beside it.
  - Guided bombs: 340 he every 0.9 s, 48 m, 7 m blast. Damage a second: 378 to infantry, 283 to light vehicles, 189 to tanks, 283 to ships.
  - F, Low Pass: The next bombs hit half as hard again but anti-air hits it more.
  - Beware: Anti-air right beside its target: after the first bomb everybody sees it for a moment.
  - Ebb: Hits what guards a crossing before it knows. Flood: Hits power plants and radar, far from the coast.
- **Pulse Array.** Switches vehicles, ships, drones and buildings off for four seconds, all in a circle. It hardly hurts them, so put guns beside it.
  - Pulse: 60 energy every 7 s, 70 m, 9 m blast. Damage a second: 9 to light vehicles, 11 to tanks, 9 to ships, 6 to aircraft.
  - Beware: Soldiers. A pulse does nothing to them.
  - Ebb: Tanks that it stops on the flats late may meet the sea there. Flood: Stops ships and hovercraft in front of your guns.
- **Exo Ranger.** Two soldiers in walking armour with a cannon on the shoulder. They leap up to 36 m over cliffs and walls by themselves when that is shorter.
  - Shoulder cannon: 100 he every 1.9 s, 54 m. Damage a second: 53 to infantry, 39 to light vehicles, 26 to tanks, 39 to ships.
  - Beware: Tanks and lightning.
  - Ebb: Go with the tanks, and leap up the last cliff. Flood: Leap over narrow channels. Otherwise they swim slowly.
- **Longhorn.** A rail gun with a reach of 82 m. The shot goes through everybody in a line. It charges for two seconds, and has to stand for that.
  - Rail gun: 300 ap every 5 s, 82 m, 4 m blast. Damage a second: 15 to infantry, 60 to light vehicles, 60 to tanks, 60 to ships.
  - Beware: Whoever comes close between two shots. The line shows where it aims: step out of it.
  - Ebb: Long lines over the open flats are what it was made for. Flood: Goes through ships that lie behind each other.

### France

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Gun Truck** | 1,100 | 18 s | 620 light | 9.5 m/s | 80 m | War Hangar | Radar Uplink |
| **Vanishing Gun** | 1,500 | 19 s | 1,700 heavy | — | 80 m | Harbour Command | War Hangar |
| **Blade Dancer** | 500 | 12 s | 480 infantry | 5.4 m/s | 75 m | Barracks | Radar Uplink |
| **Cuirassier** | 950 | 15 s | 1,000 light | 10.5 m/s | 95 m | War Hangar | Radar Uplink |

- **Gun Truck.** France's own artillery. Drives up, fires three guided shells over 100 metres, and is gone before the answer lands.
  - 155 mm guided shells: 200 x 3 he every 8.5 s, 26 to 100 m, 6 m blast. Damage a second: 71 to infantry, 53 to light vehicles, 35 to tanks, 53 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Beware: Anybody who gets close, and aircraft. It has to stand to fire, and needs somebody else's eyes.
  - Ebb: Covers the flats from high ground. Flood: Shells the lowland that nobody can reach.
- **Vanishing Gun.** A heavy gun that lies under the ground, unseen, and only comes up to shoot. Down there it takes less than half of a hit.
  - 190 mm shells: 220 ap every 5.5 s, 14 to 84 m. Damage a second: 10 to infantry, 40 to light vehicles, 40 to tanks, 40 to ships.
  - Beware: Scout drones, and soldiers beside it: it cannot hit them there.
  - Ebb: Surprises tanks on the flats from high ground. Flood: Reaches the shipping lanes. On sea legs it breaks more easily.
- **Blade Dancer.** A fencer with a blade of light. Dashes forward, turns bullets aside for a moment, and cuts vehicles open.
  - Blade of light: 150 energy every 0.9 s, 5 m. Damage a second: 125 to infantry, 167 to light vehicles, 208 to tanks, 167 to ships.
  - F, Lunge: Dashes forward and turns bullets aside for 2.5 seconds.
  - Beware: Fire, and flat open ground where everybody shoots at once.
  - Ebb: The flats are wide and flat: go at the side of others. Flood: Waits at the shore for who lands.
- **Cuirassier.** Six wheels, fast, a big gun, and a second magazine: for four seconds it shoots three times as fast.
  - 105 mm gun: 134 ap every 2.2 s, 58 m. Damage a second: 15 to infantry, 61 to light vehicles, 61 to tanks, 61 to ships.
  - F, Second Magazine: Fires at once and loads three times as fast for 4 seconds.
  - Beware: Heavy tanks in a long duel, when the second magazine is empty.
  - Ebb: Races over the hard sand, empties both magazines and is gone. Flood: Drive it home in time: wheels sink like tracks.

### Germany

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Panther** | 1,600 | 21 s | 1,300 heavy | 6.5 m/s | 90 m | War Hangar | Radar Uplink |
| **Iron Watch** | 1,850 | 24 s | 2,500 heavy | — | 85 m | Harbour Command | Radar Uplink |
| **Shield Bearer** | 500 | 11 s | 620 infantry | 3.6 m/s | 65 m | Barracks | — |
| **Workshop Walker** | 1,000 | 17 s | 850 light | 6 m/s | 75 m | War Hangar | Radar Uplink |
| **Field Turret** | 250 | 0 s | 420 light | — | 70 m |  | — |

- **Panther.** Germany's own tank, instead of the Halberd. The best in a duel, and the dearest. It shoots down the first guided missile that would hit it, and the next one 9 seconds later.
  - 130 mm cannon: 168 ap every 2.6 s, 58 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - F, Lock Down: +40% range but no movement.
  - Beware: Two missile teams at once, bombs, and numbers: it costs as much as one and a half other tanks.
  - Ebb: Holds a ramp against anybody. Flood: Keep it on high ground. It is too dear to drown.
- **Iron Watch.** Four guns, and a laser that shoots down missiles, rockets and drones around it. It repairs itself.
  - Four 57 mm guns: 56 x 4 ap every 2.2 s, 70 m. Damage a second: 25 to infantry, 102 to light vehicles, 102 to tanks, 102 to ships.
  - Beware: Its price, artillery in numbers, lightning, and too little power.
  - Ebb: Holds a ramp alone against a few tanks. Flood: Its guns reach ships near the shore.
- **Shield Bearer.** Walks in front with a tall shield. Friends within 13 m behind take only a third of what comes from the front.
  - Riot gun: 54 he every 1.3 s, 32 m. Damage a second: 42 to infantry, 31 to light vehicles, 21 to tanks, 31 to ships.
  - Beware: Shots from the side and from behind, bombs, rockets and mortars from above, and flames.
  - Ebb: Leads soldiers over the open flats. Flood: Holds the shore for those who shoot over the shield.
- **Workshop Walker.** A workshop on legs. It repairs machines within 24 m, also in a fight, and puts up a small gun beside it for 50 seconds.
  - F, Field Turret: Puts up a small gun beside it that stands for 50 seconds.
  - Beware: Everybody who gets past its guards. It has no weapon of its own.
  - Ebb: Walks behind the tanks and keeps them going. Flood: Works at the shore. It does not swim.
- **Field Turret.** A small gun that a Workshop Walker has put up. After 50 seconds it is used up.
  - Field gun: 34 he every 0.7 s, 52 m. Damage a second: 49 to infantry, 36 to light vehicles, 24 to tanks, 36 to ships, 29 to aircraft.
  - Beware: Anything that reaches further than 52 m.
  - Ebb: Guards a spot on the flats for a moment. Flood: The sea stops it.

### Pakistan

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Markhor** | 1,200 | 17 s | 620 light | 8.5 m/s | 110 m | War Hangar | Radar Uplink |
| **Crystal Spire** | 650 | 13 s | 2,300 heavy | — | 50 m | Harbour Command | Barracks |
| **Summit Guard** | 400 | 10 s | 320 infantry | 4 m/s | 85 m | Barracks | — |
| **Indus** | 1,400 | 20 s | 1,250 heavy | 6.2 m/s | 85 m | War Hangar or Naval Yard | Radar Uplink |

- **Markhor.** Pakistan's own launcher, named after its wild goat with the great horns. Shoots down aircraft, and its laser stops a missile, a rocket or a drone near it every 4 seconds. It can also stop a falling nuclear missile, but not always.
  - Shield missiles: 62 x 4 ap every 3 s, 65 m. Damage a second: 83 to aircraft.
  - Beware: Shells and tanks: it cannot hit anything on the ground. Many rockets at once.
  - Ebb: Goes with the tanks over the flats. Flood: Guards the base.
- **Crystal Spire.** Rock salt that grows and glows. It slows every enemy within 38 m and gives a third of each hit back. It heals, but it has no gun.
  - Beware: Weapons that shoot from more than 62 m away.
  - Ebb: Slow tanks stay on the flats longer, and the sea comes back. Flood: Slows ships and swimmers near the shore as well.
- **Summit Guard.** Mountain soldiers. They climb cliffs, and whoever they hit is marked: everybody hits it a quarter harder for 6 seconds.
  - Marking rifles: 44 bullet every 1.6 s, 64 m. Damage a second: 28 to infantry, 16 to light vehicles, 7 to tanks, 7 to ships, 28 to aircraft.
  - Beware: A close fight.
  - Ebb: Sit on a cliff and mark what crosses the flats. Flood: Mark ships for the guns behind them.
- **Indus.** A heavy tank that swims. It goes through the Flood like a boat, and fights there and on land.
  - 125 mm cannon: 140 ap every 2.5 s, 55 m. Damage a second: 14 to infantry, 56 to light vehicles, 56 to tanks, 56 to ships.
  - Beware: Ships while it swims: there it is slow and takes a quarter more damage.
  - Ebb: A good tank like others, only dearer. Flood: Lands where nobody expects tanks.

### Ukraine

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Steppe Raider** | 700 | 9 s | 385 light | 14.5 m/s | 105 m | War Hangar | — |
| **Windmill Coil** | 900 | 17 s | 1,200 heavy | — | 110 m | Harbour Command | Barracks |
| **Wind Rider** | 450 | 10 s | 400 infantry | 9.5 m/s | 90 m | Barracks | — |
| **Wagon Fort** | 750 | 12 s | 780 light | 7.6 m/s | 80 m | War Hangar | — |

- **Steppe Raider.** Ukraine's own pickup. Two guided missiles that reach further than a tank gun. It repairs itself when nobody hits it.
  - Guided missiles: 141 ap every 3.5 s, 58 m. Damage a second: 10 to infantry, 40 to light vehicles, 40 to tanks, 40 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Beware: Rifles and turrets. It is thin, and it cannot swim.
  - Ebb: Its time. It races over the flats and is gone before the answer comes. Flood: Stays on the high ground, or it drowns.
- **Windmill Coil.** Lightning that jumps, and 20 power for the base from the wind. It needs none from the base.
  - Lightning: 115 energy every 2.6 s, 66 m. Damage a second: 33 to infantry, 44 to light vehicles, 55 to tanks, 44 to ships.
  - Beware: Artillery. It stands high and breaks easily.
  - Ebb: Sees far over the dry flats. Flood: Stands well on sea legs, and sees ships from far away.
- **Wind Rider.** Two soldiers on electric bikes. Very fast. They throw charges while they ride by and never stop for it.
  - Thrown charge: 100 he every 2.6 s, 26 m, 3.5 m blast. Damage a second: 38 to infantry, 29 to light vehicles, 19 to tanks, 29 to ships.
  - Beware: Turrets, and woods and mud that slow them.
  - Ebb: Their time: over the hard sand to where nobody guards. Flood: Push their bikes through the water, slowly.
- **Wagon Fort.** Armoured wagons. Standing within 15 m of each other they join their armour, and soldiers beside them are covered.
  - Wagon guns: 46 he every 0.9 s, 46 m. Damage a second: 51 to infantry, 38 to light vehicles, 26 to tanks, 38 to ships, 31 to aircraft.
  - Beware: Artillery and bombs, which hit all of them at once.
  - Ebb: Close the ring on a vent and hold it. Flood: Drive them home in time: a ring does not float.

### Russia

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Furnace** | 1,200 | 20 s | 1,250 heavy | 6 m/s | 75 m | War Hangar | Radar Uplink |
| **Winter Tower** | 850 | 16 s | 1,800 heavy | — | 70 m | Command Bastion | Drill Hall |
| **Frost Walker** | 500 | 12 s | 520 infantry | 3.8 m/s | 65 m | Barracks | Radar Uplink |
| **Icebreaker** | 1,400 | 20 s | 1,500 heavy | 5.6 m/s | 80 m | War Hangar | Radar Uplink |

- **Furnace.** Russia's own launcher. Eight rockets of fire at short range burn out everything in cover.
  - Furnace rockets: 98 x 8 fire every 7 s, 12 to 50 m, 8 m blast. Damage a second: 168 to infantry, 84 to light vehicles, 39 to tanks, 45 to ships.
  - Beware: Whoever reaches further. It has to come close and stand to fire.
  - Ebb: Breaks a line on the flats. Flood: Keep it on high ground, near a ramp.
- **Winter Tower.** A stream of cold. Units get slower and slower, then they stand frozen, and frozen ones break easily.
  - Stream of cold: 22 energy every 0.5 s, 48 m, 4 m blast. Damage a second: 33 to infantry, 44 to light vehicles, 55 to tanks, 44 to ships.
  - Beware: Whoever shoots from further than 48 m, and aircraft.
  - Ebb: Whoever freezes on the flats waits there for the sea. Flood: Reaches hovercraft and ships that come close.
- **Frost Walker.** A suit against any winter and a gun of cold. Slows and freezes, and walks over water that freezes under his feet.
  - Gun of cold: 19 energy every 0.5 s, 32 m, 3.5 m blast. Damage a second: 28 to infantry, 38 to light vehicles, 48 to tanks, 38 to ships.
  - Beware: Fire and snipers.
  - Ebb: Freezes tanks on the flats until the sea comes. Flood: Walks over the sea as over land, and shoots there.
- **Icebreaker.** Freezes the shallow sea around it into a road. Your other tanks and soldiers can follow for 50 seconds, also at Flood.
  - Frost cannon: 95 energy every 2.4 s, 50 m. Damage a second: 30 to infantry, 40 to light vehicles, 49 to tanks, 40 to ships.
  - Beware: Fire melts the ice and ships break it. Whoever stands on it then has to swim.
  - Ebb: A heavy tank with a gun of cold that slows its target. Flood: Leads an army over the flats when nobody expects it. Over deep water only it can go.

### China

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Carrier Hunter** | 1,300 | 20 s | 620 light | 7.5 m/s | 80 m | War Hangar | Radar Uplink |
| **Firework Battery** | 900 | 15 s | 1,400 heavy | — | 85 m | Command Bastion | Drill Hall |
| **Thunder Drummer** | 450 | 12 s | 360 infantry | 3.8 m/s | 60 m | Barracks | Radar Uplink |
| **Clay Guard** | 1,100 | 16 s | 1,500 light | 4.6 m/s | 75 m | War Hangar | Radar Uplink |

- **Carrier Hunter.** China's own launcher. One hypersonic missile hits ships and tanks from 135 metres, too fast to run from.
  - Hypersonic missile: 780 ap every 12 s, 35 to 135 m. Damage a second: 65 to light vehicles, 65 to tanks, 65 to ships.
  - Beware: It needs somebody who sees the target, 12 seconds to load, and guards: from near it is helpless.
  - Ebb: Beached ships cannot run. Flood: Its time. It holds a fleet away from the shore.
- **Firework Battery.** Sixteen small rockets into the sky and on the ground, far apart, bright and loud. Good against crowds and aircraft.
  - Firework rockets: 26 x 16 he every 9 s, 8 to 82 m, 3.5 m blast. Damage a second: 46 to infantry, 35 to light vehicles, 23 to tanks, 35 to ships, 28 to aircraft.
  - Beware: One strong tank: each rocket is weak. Lasers stop some of them.
  - Ebb: Finds soldiers on the open flats. Flood: Little against ships. Keeps drones away.
- **Thunder Drummer.** Great drums on his back. Friends within 26 m walk a quarter faster and shoot a quarter faster.
  - Beware: He has no weapon. Whoever gets him ends the music.
  - Ebb: Brings the tanks over the flats in time. Flood: Stands behind the guns at the shore.
- **Clay Guard.** Three walking robots of fired clay for the price of one tank. They have no crew, so nobody takes them over, and no tank drives over them.
  - Clay crossbows: 126 he every 2.2 s, 52 m. Damage a second: 57 to infantry, 43 to light vehicles, 29 to tanks, 43 to ships.
  - Beware: Shells with a wide blast, and pulses.
  - Ebb: Walk over the flats beside the soldiers. Flood: Wade and swim slowly, and cannot shoot in deep water.

### Egypt

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Crossing Rig** | 750 | 16 s | 800 light | 8 m/s | 80 m | War Hangar or Naval Yard | — |
| **Pharos** | 1,500 | 22 s | 1,800 heavy | — | 170 m | Command Bastion | Tech Works |
| **Sand Conjurer** | 500 | 12 s | 240 infantry | 3.8 m/s | 75 m | Barracks | Radar Uplink |
| **Sun Chariot** | 850 | 12 s | 420 light | 16 m/s | 100 m | War Hangar | — |

- **Crossing Rig.** Egypt's own floating engineers. Repairs and captures like a crew on foot, crosses any water, and lays floats: tanks beside it ride out the Flood as long as it stands still.
  - F, Field Workshop: Repairs everything near for 8 seconds.
  - Beware: When it is lost, the tanks beside it drown. It has no weapon.
  - Ebb: Repairs tanks on the flats. Flood: Carries a tank platoon in the middle of the sea.
- **Pharos.** A lighthouse with a burning mirror. It sees 170 m far, and its beam gets hotter the longer it rests on one target.
  - Burning mirror: 24 energy every 0.5 s, 80 m. Damage a second: 36 to infantry, 48 to light vehicles, 60 to tanks, 48 to ships.
  - Beware: Many small targets, and a loss of power.
  - Ebb: Sees tanks long before they are near. Flood: Sees a fleet from far away and burns the first ship.
- **Sand Conjurer.** A magician of the desert. Raises a sandstorm for 18 seconds: friends in it are only seen from very near, and enemies in it are slow.
  - F, Sandstorm: Raises a storm that hides everybody near for 18 seconds.
  - Beware: Whoever is inside the storm already. He has no weapon.
  - Ebb: On dry ground the storm reaches 28 m to all sides. Flood: Over water there is little sand: the storm is only half as wide.
- **Sun Chariot.** Light and very fast. It never stops to shoot: its beam leaves the ground burning behind it.
  - Beam of the sun: 30 energy every 0.6 s, 40 m. Damage a second: 38 to infantry, 50 to light vehicles, 62 to tanks, 50 to ships.
  - Beware: Rifles and rows of guns. It breaks easily.
  - Ebb: Draws lines of fire over the hard sand. Flood: Too light for the sea: it stays on land.

### North Korea

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sea Tigers** | 680 | 11 s | 430 light | 14 m/s | 100 m | War Hangar or Naval Yard | — |
| **Tunnel Gun** | 1,000 | 17 s | 2,600 heavy | — | 70 m | Command Bastion | Drill Hall |
| **Mole** | 500 | 12 s | 420 infantry | 4 m/s | 60 m | Barracks | Radar Uplink |
| **Turtle** | 1,400 | 19 s | 1,700 heavy | 5 m/s | 65 m | War Hangar or Naval Yard | Radar Uplink |

- **Sea Tigers.** North Korea's own boat, instead of the Mule. Enemies see it only from very near, or when it has fired. Its charges break buildings and board ships.
  - Boarding guns and charges: 81 he every 1.2 s, 46 m. Damage a second: 68 to infantry, 51 to light vehicles, 34 to tanks, 51 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Beware: Tanks and turrets in an open fight.
  - Ebb: Glides over the flats to a base that expects nobody. Flood: Its time. Every shore is a door.
- **Tunnel Gun.** A gun over the mouth of a tunnel. With two of them soldiers walk in here and come out there: send them to the mouth.
  - 105 mm gun: 150 ap every 2.3 s, 64 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - Beware: Engineers, and shells from far away.
  - Ebb: Soldiers get to the edge of the flats at once. Flood: Soldiers get from one side to the other under the sea.
- **Mole.** Digs himself in on every longer way without a fight, up to 420 m, and comes up somewhere else: behind the lines. His charges break buildings.
  - Digging charge: 100 he every 2 s, 24 m, 3 m blast. Damage a second: 50 to infantry, 38 to light vehicles, 25 to tanks, 38 to ships.
  - Beware: The ground shakes where he digs, and turrets wait there. He cannot shoot below.
  - Ebb: Digs under the dry flats to the other side. Flood: The sea stops him: he does not dig under water.
- **Turtle.** Closed it takes less than a third of the damage. It opens to throw flames on all sides, 24 m far, and it swims.
  - Flames on all sides: 46 fire every 0.5 s, 24 m, 6 m blast. Damage a second: 138 to infantry, 69 to light vehicles, 32 to tanks, 37 to ships.
  - Beware: Keep further away than 24 m, and shoot when it is open.
  - Ebb: Crawls into the middle of them and opens. Flood: Swims slowly and lands closed.

### Iran

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Drone Truck** | 850 | 14 s | 460 light | 10.5 m/s | 85 m | War Hangar | Radar Uplink |
| **Falcon Loft** | 1,200 | 18 s | 1,300 heavy | — | 95 m | Command Bastion | Foundry |
| **Falconer** | 600 | 12 s | 280 infantry | 3.8 m/s | 120 m | Barracks | Radar Uplink |
| **Mirror Tank** | 1,250 | 17 s | 1,250 heavy | 6.2 m/s | 85 m | War Hangar | Radar Uplink |

- **Drone Truck.** Iran's own truck. Launches four small drones that dive at one target, over cliffs and houses.
  - Attack drones: 118 x 4 he every 7 s, 14 to 88 m. Damage a second: 67 to infantry, 51 to light vehicles, 34 to tanks, 51 to ships.
  - Beware: Lasers and guards that shoot drones down, and anybody who gets close.
  - Ebb: Hits tanks that queue at a ramp. Flood: Reaches ships from the shore.
- **Falcon Loft.** Small drones sit on it. They rise by themselves, hunt what comes near, dive at it and return to load.
  - Falcon drones: 80 x 5 he every 9 s, 95 m. Damage a second: 44 to infantry, 33 to light vehicles, 22 to tanks, 33 to ships, 27 to aircraft.
  - Beware: Lasers, jamming, and enemies in numbers while the drones load.
  - Ebb: Its drones find everybody on the flats. Flood: The sea does not matter to its drones.
- **Falconer.** A robot falcon on her arm. It strikes 74 m away and comes back, and she calls enemy drones within 62 m to her side.
  - Robot falcon: 150 he every 5 s, 74 m. Damage a second: 30 to infantry, 22 to light vehicles, 15 to tanks, 22 to ships, 18 to aircraft.
  - Beware: Rifles, when the falcon is away.
  - Ebb: Sees far over the flats. Flood: Her falcon does not mind the sea.
- **Mirror Tank.** Plates of mirror work. Three quarters of every beam, bolt of light and lightning aimed at it go back to where they came from.
  - Mirror lance: 122 ap every 2.6 s, 52 m. Damage a second: 12 to infantry, 47 to light vehicles, 47 to tanks, 47 to ships.
  - Beware: Plain old shells, missiles and fire.
  - Ebb: Leads the way against lances and lightning. Flood: Stays on land, and shines back at ships.
