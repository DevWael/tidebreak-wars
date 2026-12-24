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

- **Riflemen.** Cheap infantry. Beats other infantry and light vehicles, holds ground, shoots at drones.
  - Assault rifles: 14 bullet every 0.6 s, 45 m. Damage a second: 23 to infantry, 14 to light vehicles, 6 to tanks, 6 to ships, 23 to aircraft.
  - F, Dig In: Half the damage but no movement.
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

### Vehicles

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Halberd** | 1,100 | 16 s | 1,200 heavy | 6.5 m/s | 85 m | War Hangar | Radar Uplink |
| **Skiff Lancer** | 700 | 10 s | 420 light | 13 m/s | 100 m | War Hangar or Naval Yard | — |
| **Lightkeeper** | 850 | 13 s | 520 light | 9 m/s | 90 m | War Hangar | Radar Uplink |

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

### Aircraft

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Gull Drone** | 250 | 6 s | 120 air | 20 m/s | 130 m | Barracks | — |
| **Kestrel** | 1,200 | 20 s | 600 air | 40 m/s | 100 m | Airfield | — |
| **Nightjar** | 1,500 | 24 s | 620 air | 36 m/s | 90 m | Airfield | — |
| **Shrike** | 650 | 11 s | 160 air | 17 m/s | 90 m | Airfield | — |
| **Hush** | 900 | 15 s | 320 air | 16 m/s | 90 m | Airfield | — |

- **Gull Drone.** Small scout drone. Sees far, over every cliff, and tells who hides.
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

- **Lamplighter.** Frigate. Rules the coast and the harbour with a long gun.
  - 76 mm deck gun: 140 ap every 2 s, 70 m. Damage a second: 18 to infantry, 70 to light vehicles, 70 to tanks, 70 to ships.
  - Sea missiles: 60 x 2 ap every 2.5 s, 80 m. Damage a second: 48 to aircraft.
  - Beware: Missile teams on the shore, other ships, and falling water.
  - Ebb: Kept to deep water. On the sand it still fires but cannot move. Flood: Its time. It sails over the flats and shells the lowland.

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
- **Naval Yard.** Makes ships and hovercraft and repairs them. Needs water that is deep at every tide.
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

- **Sentinel Turret.** Guards against tanks, ships and vehicles.
  - Twin lance: 180 energy every 2 s, 70 m. Damage a second: 68 to infantry, 90 to light vehicles, 112 to tanks, 90 to ships.
  - Beware: Too little power, and squads of infantry.
- **Skyguard Battery.** Shoots down jets and drones. Four missiles at a time.
  - Skyguard missiles: 50 x 4 ap every 3 s, 95 m. Damage a second: 67 to aircraft.
  - Beware: It cannot hit anything on the ground.
