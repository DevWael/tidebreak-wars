# The armies as they are in the game

This page is written by `tools/army_page.py` from the tables in `data/game`, so it always says what the game does. Change the tables, not this page.
Each unit has one job, one ability (F) and a clear counter, and the sea matters to every one of them.

## NATO

### Infantry

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Riflemen** | 200 | 7 s | 400 infantry | 4 m/s | 70 m | Barracks | — |
| **Missile Team** | 350 | 10 s | 250 infantry | 3.6 m/s | 70 m | Barracks | — |
| **Engineers** | 500 | 10 s | 160 infantry | 3.6 m/s | 40 m | Barracks | — |
| **Hacker** | 450 | 11 s | 140 infantry | 3.8 m/s | 80 m | Barracks | Radar Uplink |
| **Longshot** | 450 | 11 s | 130 infantry | 4.7 m/s | 105 m | Barracks | Radar Uplink |
| **Sky Trooper** | 500 | 11 s | 420 infantry | 4.2 m/s | 80 m | Barracks | — |
| **Illusionist** | 550 | 12 s | 170 infantry | 3.8 m/s | 70 m | Barracks | Radar Uplink |
| **Understudy** | 800 | 14 s | 400 infantry | 4.2 m/s | 70 m | Barracks | Radar Uplink |

- **Riflemen.** Cheap soldiers with rifles. They can also shoot at drones.
  - Assault rifles: 14 bullet every 0.6 s, 45 m. Damage a second: 23 to infantry, 14 to light vehicles, 6 to tanks, 6 to ships, 23 to aircraft.
  - F, Dig In: Half damage. Cannot move.
  - Strong against: Soldiers, vehicles.
  - Weak against: Tanks, artillery.
  - Sea: Can swim, but slowly and without shooting.
- **Missile Team.** Soldiers with guided missiles. They shoot a little further than tanks.
  - Guided rockets: 110 ap every 3.5 s, 60 m. Damage a second: 8 to infantry, 31 to light vehicles, 31 to tanks, 31 to ships.
  - F, Quick Load: Reloads twice as fast for 7 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers with rifles.
  - Sea: Can swim, but slowly and without shooting.
- **Engineers.** Repair buildings, vehicles and ships. They can also take an enemy building that is badly damaged. No weapon.
  - F, Field Workshop: Repairs all nearby for 8 seconds.
  - Weak against: All enemies.
  - Sea: Can swim, but slowly.
- **Hacker.** Switches off an enemy building for 15 seconds, from 75 m away. Turrets stop shooting. No weapon.
  - F, Cover Tracks: Only those close by find the hacker for 10 seconds.
  - Strong against: Turrets, power plants, extractors.
  - Weak against: All enemies.
  - Sea: Can swim, but cannot hack in the water.
- **Longshot.** Sniper. Reaches 105 m and kills a soldier with one shot. Hard to see while he does not move.
  - Long rifle: 170 bullet every 3 s, 105 m. Damage a second: 57 to infantry, 34 to light vehicles, 57 to aircraft.
  - Strong against: Soldiers.
  - Weak against: Vehicles, scout drones.
  - Sea: Can swim, but slowly and without shooting.
- **Sky Trooper.** Soldiers with jet packs. They jump over cliffs, walls, buildings and water, up to 42 m.
  - Lance carbines: 44 energy every 0.9 s, 42 m. Damage a second: 37 to infantry, 49 to light vehicles, 61 to tanks, 49 to ships, 37 to aircraft.
  - Strong against: Vehicles, tanks.
  - Weak against: Soldiers with rifles, anti-air.
  - Sea: Can jump over narrow water.
- **Illusionist.** Makes 3 fake copies of your best units near him. Enemies shoot at the copies. No weapon.
  - F, Curtain Up: Makes 3 copies of units nearby for 25 seconds.
  - Weak against: All enemies.
  - Sea: Can swim, but slowly.
- **Understudy.** A spy. Looks like an enemy soldier and robs enemy buildings. Comes out again after a theft. No weapon.
  - Strong against: Buildings.
  - Weak against: Scout drones, turrets, walls.
  - Sea: Can swim.

### Vehicles

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Halberd** | 1,100 | 16 s | 1,200 heavy | 6.5 m/s | 85 m | War Hangar | Radar Uplink |
| **Skiff Lancer** | 750 | 10 s | 420 light | 13 m/s | 100 m | War Hangar or Naval Yard | — |
| **Lightkeeper** | 750 | 13 s | 600 light | 9 m/s | 90 m | War Hangar | Radar Uplink |
| **Chameleon** | 1,000 | 16 s | 1,000 heavy | 6.6 m/s | 95 m | War Hangar | Radar Uplink |
| **Refractor** | 1,100 | 18 s | 620 light | 7 m/s | 90 m | War Hangar | Radar Uplink |
| **Strider** | 1,050 | 17 s | 900 light | 7 m/s | 105 m | War Hangar | Radar Uplink |
| **Base Carrier** | 3,500 | 60 s | 3,000 heavy | 4.6 m/s | 60 m | War Hangar | — |
| **Gold Runner** | 600 | 12 s | 700 light | 10.5 m/s | 55 m | War Hangar | Gold Refinery |
| **Longlight** | 7,000 | 220 s | 9,500 heavy | 3.4 m/s | 140 m | Deep Cradle | — |

- **Halberd.** Your main tank. Strong in most fights, and it can drive over soldiers.
  - Lance cannon: 120 energy every 2.5 s, 55 m. Damage a second: 36 to infantry, 48 to light vehicles, 60 to tanks, 48 to ships.
  - F, Lock Down: +40% range but cannot move.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Missile soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Skiff Lancer.** Very fast vehicle for quick attacks. Good for taking vents and for hunting in groups. Weak against buildings.
  - Twin lance guns: 64 energy every 1.2 s, 50 m. Damage a second: 40 to infantry, 53 to light vehicles, 67 to tanks, 53 to ships; to buildings only 45%.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Vehicles, single tanks, ships.
  - Weak against: Turrets, groups of tanks, groups of soldiers.
  - Sea: Drives on land and on water.
- **Lightkeeper.** Laser truck that protects your army. It shoots down drones, missiles and rockets.
  - Defence laser: 22 energy every 0.25 s, 50 m. Damage a second: 66 to aircraft.
  - F, Overcharge: The laser works twice as fast for 6 seconds.
  - Strong against: Drones, missiles, rockets.
  - Weak against: Tanks, vehicles, soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Chameleon.** A tank that looks like a tree, a rock or a wreck after it has stood still for four seconds. Its first shot from there does much more damage.
  - Hidden cannon: 125 ap every 2.6 s, 56 m. Damage a second: 12 to infantry, 48 to light vehicles, 48 to tanks, 48 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Soldiers, drones.
  - Sea: Drowns on low ground when the sea comes.
- **Refractor.** Shoots a long beam that splits at the target and hits up to three more beside it. It has to stand to shoot.
  - Breaking beam: 150 energy every 3 s, 74 m. Damage a second: 38 to infantry, 50 to light vehicles, 62 to tanks, 50 to ships.
  - Strong against: Groups of vehicles, groups of tanks.
  - Weak against: Fast vehicles, artillery.
  - Sea: Drowns on low ground when the sea comes.
- **Strider.** Walks on four long legs over cliffs and through the sea. Shoots at drones too.
  - Twin autocannons: 56 x 2 he every 1.4 s, 50 m. Damage a second: 80 to infantry, 60 to light vehicles, 40 to tanks, 60 to ships, 48 to aircraft.
  - Strong against: Soldiers, vehicles, drones.
  - Weak against: Tanks, missile soldiers.
  - Sea: Walks on land and through the sea.
- **Base Carrier.** A base that can drive. Unfold it anywhere on land, then you can build around it. You can fold it up and move again. No weapon.
  - Weak against: All enemies.
  - Sea: Drowns on low ground when the sea comes.
- **Gold Runner.** Truck that brings gold home by itself. Fast but weak. Drives home when enemies shoot at it. No weapon.
  - Weak against: All enemies.
  - Sea: Leaves low ground before the sea comes.
- **Longlight.** A walking lighthouse. Its ray burns everything on one line, its drones strike far away. You can build only one in a match.
  - Lantern ray: 240 energy every 3 s, 105 m, 5 m blast. Damage a second: 60 to infantry, 80 to light vehicles, 100 to tanks, 80 to ships.
  - F, Great Light: Blinds all enemies nearby for 8 seconds.
  - Strong against: Tanks, ships.
  - Weak against: Many units at once.
  - Sea: Walks everywhere. Only in the sea does its shield come back..

### Aircraft

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Gull Drone** | 250 | 6 s | 120 air | 20 m/s | 130 m | Barracks | — |
| **Kestrel** | 1,200 | 20 s | 600 air | 40 m/s | 100 m | Airfield | — |
| **Nightjar** | 1,500 | 24 s | 620 air | 36 m/s | 90 m | Airfield | — |
| **Shrike** | 650 | 11 s | 160 air | 17 m/s | 90 m | Airfield | — |
| **Hush** | 900 | 15 s | 320 air | 16 m/s | 90 m | Airfield | — |
| **Hammerhead** | 1,180 | 17 s | 520 air | 17 m/s | 95 m | Airfield | — |
| **Cloudbreaker** | 3,000 | 30 s | 1,200 air | 16 m/s | 110 m | Airfield | — |
| **Haversack** | 800 | 14 s | 520 air | 20 m/s | 90 m | Airfield | — |

- **Gull Drone.** Small scout drone. It sees far and finds hidden units. No weapon.
  - F, Full Sweep: Sees further and finds hidden units for 8 seconds.
  - Strong against: Hidden units, submarines.
  - Weak against: Soldiers with rifles, anti-air, fighters.
- **Kestrel.** Fast fighter jet. It shoots down aircraft and protects your base by itself.
  - Air missiles: 95 ap every 0.9 s, 75 m. Damage a second: 106 to aircraft.
  - F, Afterburner: 60% faster for 5 seconds.
  - Strong against: All aircraft.
  - Weak against: Anti-air turrets, warships.
- **Nightjar.** Bomber with 2 heavy bombs. After the attack it flies home to reload.
  - Guided bombs: 340 he every 0.9 s, 48 m, 7 m blast. Damage a second: 378 to infantry, 283 to light vehicles, 189 to tanks, 283 to ships.
  - F, Low Pass: Next bombs +50% damage. Takes more damage.
  - Strong against: Buildings, ships.
  - Weak against: Anti-air, fighters.
- **Shrike.** Attack drone with missiles. It hits tanks from above, where they are weak.
  - Top-attack missile: 130 ap every 4 s, 45 m. Damage a second: 8 to infantry, 32 to light vehicles, 32 to tanks, 32 to ships.
  - F, Jink: Takes half the damage and flies faster for 5 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers with rifles, anti-air, fighters, jammers.
- **Hush.** Flying jammer that protects your army. Enemy drones near it crash, and half of the guided missiles fired at units near it miss. No weapon.
  - F, Full Power: Jams +50% further for 8 seconds.
  - Strong against: Drones, missiles.
  - Weak against: Anti-air, fighters.
- **Hammerhead.** Attack helicopter. It hides low behind a cliff, comes up, fires 4 missiles and goes down again. It finds the cliff by itself.
  - Cliff missiles: 59 x 4 ap every 5 s, 62 m. Damage a second: 12 to infantry, 47 to light vehicles, 47 to tanks, 47 to ships.
  - F, Rapid Salvo: Loads twice as fast for 10 seconds.
  - Strong against: Tanks, vehicles, turrets.
  - Weak against: Fighters, soldiers with rifles.
- **Cloudbreaker.** Big gunship. It flies in a circle over one place and fires down all the time. Send it, and it stays there.
  - Side guns: 40 x 2 he every 0.4 s, 50 m, 2.5 m blast. Damage a second: 200 to infantry, 150 to light vehicles, 100 to tanks, 150 to ships.
  - F, Rapid Salvo: Loads twice as fast for 10 seconds.
  - Strong against: Soldiers, vehicles, buildings.
  - Weak against: Fighters, anti-air.
  - Sea: Good against ships too.
- **Haversack.** Fast transport helicopter. It carries 4 squads of soldiers or 2 vehicles. No weapon.
  - Weak against: Anti-air turrets, fighters.

### Ships

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Lamplighter** | 1,450 | 19 s | 1,500 hull | 8 m/s | 105 m | Naval Yard | Radar Uplink |
| **Moray** | 1,600 | 23 s | 1,400 hull | 8.4 m/s | 95 m | Naval Yard | Radar Uplink |
| **Coxswain** | 500 | 9 s | 560 hull | 13 m/s | 100 m | Naval Yard | — |
| **Dovecote** | 2,400 | 27 s | 1,700 hull | 6.4 m/s | 115 m | Naval Yard | Radar Uplink |
| **Drawbridge** | 800 | 14 s | 1,900 hull | 15 m/s | 85 m | Naval Yard | — |

- **Lamplighter.** Warship with a long-range gun. It can also shoot at aircraft and find submarines.
  - 76 mm deck gun: 140 ap every 2 s, 70 m. Damage a second: 18 to infantry, 70 to light vehicles, 70 to tanks, 70 to ships.
  - Sea missiles: 53 x 2 ap every 2.5 s, 80 m. Damage a second: 42 to aircraft.
  - F, Sonar Ping: Finds hidden submarines and boats within 60 m for 8 seconds.
  - Strong against: Ships, tanks, aircraft.
  - Weak against: Missile soldiers, submarines.
  - Sea: Cannot move when the water is gone.
- **Moray.** Hunter submarine. It finds other submarines and is hard to find. It has no gun for targets on land.
  - Homing torpedoes: 370 x 2 ap every 8 s, 66 m. Damage a second: 92 to ships.
  - F, Silent Running: Hard to find for 10 seconds. Slow and cannot shoot.
  - Strong against: Ships, submarines.
  - Weak against: Scout drones.
  - Sea: Can hide only in deep water.
- **Coxswain.** Small, fast patrol boat. It finds submarines and drops charges on them.
  - 35 mm gun: 36 he every 0.5 s, 50 m. Damage a second: 72 to infantry, 54 to light vehicles, 36 to tanks, 54 to ships, 43 to aircraft.
  - Rocket charges: 130 ap every 4 s, 54 m. Damage a second: 32 to ships.
  - F, Sonar Ping: Finds hidden submarines and boats within 60 m for 8 seconds.
  - Strong against: Submarines, soldiers, drones.
  - Weak against: Lamplighter, tanks.
  - Sea: Stops when the water is gone.
- **Dovecote.** Ship with 6 attack drones. They attack one target from very far away and then fly back.
  - Dive drones: 68 x 6 he every 9 s, 18 to 130 m. Damage a second: 45 to infantry, 34 to light vehicles, 23 to tanks, 34 to ships, 27 to aircraft.
  - F, Lead Drone: Shows the nearest enemy building for 12 seconds.
  - Strong against: Soldiers, turrets, tanks.
  - Weak against: Splinter, submarines, anti-air.
  - Sea: Stay in deep water. It can attack from there at any time.
- **Drawbridge.** Landing ship. It carries 8 squads of soldiers or 4 vehicles, and puts them on any beach. No weapon.
  - Weak against: Ships, turrets, aircraft.
  - Sea: Sits on the ground when the water is gone.

### Buildings

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Harbour Command** | 3,500 | 60 s | 5,000 heavy | — | 150 m | Harbour Command | War Hangar |
| **Fusion Plant** | 665 | 15 s | 1,600 heavy | — | 60 m | Harbour Command | — |
| **Brine Extractor** | 1,200 | 20 s | 1,800 heavy | — | 60 m | Harbour Command | — |
| **War Hangar** | 1,750 | 30 s | 3,000 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Naval Yard** | 1,600 | 30 s | 3,200 hull | — | 60 m | Harbour Command | Fusion Plant |
| **Radar Uplink** | 1,000 | 25 s | 1,800 heavy | — | 120 m | Harbour Command | War Hangar |
| **Barracks** | 460 | 15 s | 1,800 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Airfield** | 1,500 | 30 s | 2,400 heavy | — | 90 m | Harbour Command | Radar Uplink |
| **Gold Refinery** | 1,500 | 22 s | 2,200 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Oil Refinery** | 1,300 | 24 s | 1,500 heavy | — | 60 m | Harbour Command | Fusion Plant |
| **Deep Cradle** | 2,000 | 40 s | 3,600 heavy | — | 70 m | Harbour Command | Radar Uplink |

- **Harbour Command.** Your main building. It lets you build all other buildings and earns a little money.
  - Weak against: Engineers, bombers, artillery.
- **Fusion Plant.** Makes power for your base. Without enough power, everything works at half speed and turrets stop shooting.
  - Weak against: Fast vehicles, bombers, artillery.
- **Brine Extractor.** Earns money all the time. Build it on a vent that you hold.
  - Weak against: Fast vehicles, engineers.
- **War Hangar.** Builds tanks and vehicles. Also repairs vehicles that stand near it.
  - Weak against: Engineers, bombers, artillery.
- **Naval Yard.** Builds ships and hovercraft, and repairs them. Also finds hidden submarines within 45 m.
  - Weak against: Tanks, submarines, bombers.
- **Radar Uplink.** Unlocks stronger units and buildings: tanks, warships, the airfield and big weapons. Also sees far.
  - Weak against: Bombers, artillery.
- **Barracks.** Trains soldiers. Also heals soldiers who stand near it.
  - Weak against: Tanks, bombers, artillery.
- **Airfield.** Builds jets and drones. It has places for 3 jets, where they land, reload and are repaired.
  - Weak against: Bombers, artillery.
- **Gold Refinery.** Gold trucks bring their gold here. One truck comes with it. Build it close to the gold.
  - Weak against: Engineers, bombers, artillery.
- **Oil Refinery.** Earns money all the time, without a vent. Each extra one in the same base earns less. When it is destroyed, it explodes.
  - Weak against: Engineers, bombers, artillery.
- **Deep Cradle.** Builds the Longlight. Everybody hears it and can see it.
  - Weak against: Bombers, artillery, tanks.
  - Sea: Needs dry ground or sea legs..

### Defences

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sentinel Turret** | 720 | 15 s | 1,600 heavy | — | 80 m | Harbour Command | Fusion Plant |
| **Skyguard Battery** | 900 | 15 s | 1,400 heavy | — | 110 m | Harbour Command | Barracks |
| **Lens Tower** | 1,100 | 18 s | 1,300 heavy | — | 90 m | Harbour Command | Radar Uplink |
| **Shield Dome** | 1,300 | 20 s | 1,500 heavy | — | 60 m | Harbour Command | Radar Uplink |
| **Harpoon Pier** | 850 | 16 s | 1,700 hull | — | 90 m | Harbour Command | Naval Yard |

- **Sentinel Turret.** Turret that shoots at tanks, vehicles and ships. Needs power.
  - Twin lance: 180 energy every 2 s, 70 m. Damage a second: 68 to infantry, 90 to light vehicles, 112 to tanks, 90 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Groups of soldiers, artillery.
- **Skyguard Battery.** Turret that shoots down aircraft. Fires 4 missiles at a time. Needs power.
  - Skyguard missiles: 50 x 4 ap every 3 s, 95 m. Damage a second: 67 to aircraft.
  - Strong against: All aircraft.
  - Weak against: Soldiers, tanks, artillery.
- **Lens Tower.** Laser tower. Its beam hits one enemy and jumps to 3 more. Build several close together to make them stronger. Needs power.
  - Lens beam: 150 energy every 2.4 s, 78 m. Damage a second: 47 to infantry, 62 to light vehicles, 78 to tanks, 62 to ships.
  - Strong against: Tanks, ships, groups of units.
  - Weak against: Artillery.
- **Shield Dome.** Makes a shield, 30 m to each side. It stops shells, rockets, missiles and bombs until it is used up. Then it needs 50 seconds to come back. Needs power.
  - Weak against: Tanks inside the shield, lasers, lightning.
- **Harpoon Pier.** Defence in the water. Its harpoons damage ships and submarines and hold them in place for a moment. Needs power.
  - Harpoons: 250 ap every 4.5 s, 85 m. Damage a second: 56 to ships.
  - Strong against: Ships, submarines.
  - Weak against: Tanks, hovercraft, aircraft.

## Soviet Union

### Infantry

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Conscripts** | 150 | 6 s | 300 infantry | 4 m/s | 65 m | Drill Hall | — |
| **Grenadiers** | 300 | 9 s | 270 infantry | 3.8 m/s | 65 m | Drill Hall | — |
| **Sappers** | 450 | 10 s | 180 infantry | 3.6 m/s | 40 m | Drill Hall | — |
| **Codebreaker** | 400 | 11 s | 150 infantry | 3.8 m/s | 75 m | Drill Hall | Tech Works |
| **Volt Trooper** | 550 | 11 s | 450 infantry | 3.4 m/s | 65 m | Drill Hall | — |
| **Stoker** | 400 | 9 s | 390 infantry | 3.8 m/s | 60 m | Drill Hall | — |
| **Mesmer** | 900 | 16 s | 190 infantry | 3.6 m/s | 75 m | Drill Hall | Tech Works |
| **Rusalka** | 500 | 12 s | 440 infantry | 4.2 m/s | 70 m | Drill Hall | Tech Works |

- **Conscripts.** Very cheap soldiers with rifles. They can also shoot at drones.
  - Assault rifles: 12 bullet every 0.6 s, 42 m. Damage a second: 20 to infantry, 12 to light vehicles, 5 to tanks, 5 to ships, 20 to aircraft.
  - F, Dig In: Half damage. Cannot move.
  - Strong against: Soldiers, vehicles.
  - Weak against: Tanks, artillery.
  - Sea: Can swim, but slowly and without shooting.
- **Grenadiers.** Cheap soldiers with rocket grenades. They often miss enemies who keep moving.
  - Rocket grenades: 130 ap every 3.4 s, 50 m, 1.8 m blast. Damage a second: 10 to infantry, 38 to light vehicles, 38 to tanks, 38 to ships.
  - F, Quick Load: Reloads twice as fast for 7 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers with rifles.
  - Sea: Can swim, but slowly and without shooting.
- **Sappers.** Repair buildings, vehicles and ships. They can also take an enemy building that is badly damaged. No weapon.
  - F, Field Workshop: Repairs all nearby for 8 seconds.
  - Weak against: All enemies.
  - Sea: Can swim, but slowly.
- **Codebreaker.** Switches off an enemy building for 15 seconds, from 75 m away. Turrets stop shooting. No weapon.
  - F, Cover Tracks: Only those close by find the hacker for 10 seconds.
  - Strong against: Turrets, power plants, extractors.
  - Weak against: All enemies.
  - Sea: Can swim, but cannot hack in the water.
- **Volt Trooper.** Soldier in a heavy suit with lightning gloves. Stops a tank for a moment. Tanks cannot drive over him.
  - Lightning: 95 energy every 2.4 s, 34 m. Damage a second: 30 to infantry, 40 to light vehicles, 49 to tanks, 40 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Soldiers with rifles, snipers.
  - Sea: Can swim, but slowly and without shooting.
- **Stoker.** Soldiers with flame throwers. They burn enemies out of houses, woods and trenches.
  - Flame thrower: 28 fire every 0.5 s, 24 m, 4.5 m blast. Damage a second: 84 to infantry, 42 to light vehicles, 20 to tanks, 22 to ships.
  - Strong against: Soldiers.
  - Weak against: Snipers, tanks, turrets.
  - Sea: Can swim, but slowly and without shooting.
- **Mesmer.** Takes control of an enemy unit within 55 m. You keep it as long as he lives and stays near it. No weapon.
  - Strong against: Strong tanks, strong ships.
  - Weak against: Snipers, drones, turrets.
  - Sea: Can swim, but slowly.
- **Rusalka.** A spy. Looks like an enemy soldier and robs one enemy building. No weapon.
  - Strong against: Buildings.
  - Weak against: Scout drones, turrets, walls, sonar.
  - Sea: Swims fast, and is hard to find in deep water.

### Vehicles

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Mule** | 765 | 11 s | 700 light | 11.2 m/s | 90 m | Foundry or Dry Dock | — |
| **Bulwark** | 1,250 | 18 s | 1,850 heavy | 5.6 m/s | 80 m | Foundry | Tech Works |
| **Thunderhead** | 1,300 | 19 s | 700 light | 7 m/s | 75 m | Foundry | Tech Works |
| **Static** | 800 | 13 s | 520 light | 8 m/s | 80 m | Foundry | Tech Works |
| **Coil Crawler** | 1,250 | 18 s | 1,500 heavy | 5.6 m/s | 75 m | Foundry | Tech Works |
| **Colossus** | 5,600 | 50 s | 5,400 heavy | 3.6 m/s | 100 m | Foundry | Tech Works |
| **Magnet Crane** | 1,100 | 17 s | 1,300 heavy | 5.4 m/s | 80 m | Foundry | Tech Works |
| **Crawling Bastion** | 3,500 | 65 s | 3,800 heavy | 4 m/s | 55 m | Foundry | — |
| **Gold Crawler** | 750 | 15 s | 1,300 heavy | 7.2 m/s | 55 m | Foundry | Gold Smelter |
| **Domna** | 7,000 | 220 s | 17,000 heavy | 3 m/s | 120 m | Casting Pit | — |

- **Mule.** Vehicle with a machine cannon. Good for quick attacks and for taking vents. It can also shoot at drones. Weak against buildings.
  - 30 mm autocannon: 37 he every 0.5 s, 46 m. Damage a second: 74 to infantry, 56 to light vehicles, 37 to tanks, 56 to ships, 44 to aircraft; to buildings only 50%.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Soldiers, vehicles.
  - Weak against: Tanks, turrets.
  - Sea: Drives on land and on water.
- **Bulwark.** Very strong and slow tank with two guns. It can drive over soldiers.
  - Twin 125 mm guns: 104 x 2 ap every 3.2 s, 52 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - F, Ram Speed: 70% faster and stronger for 4 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Missile soldiers, attack drones.
  - Sea: Drowns on low ground when the sea comes.
- **Thunderhead.** Rocket truck that shoots 115 m far. It hits everything in a circle. It must stop to shoot, and another unit has to see the target.
  - Rocket battery: 62 x 12 he every 10 s, 38 to 115 m, 5 m blast. Damage a second: 74 to infantry, 56 to light vehicles, 37 to tanks, 56 to ships.
  - F, Rapid Salvo: Loads twice as fast for 10 seconds.
  - Strong against: Soldiers, buildings.
  - Weak against: Fast vehicles, lasers.
  - Sea: Drowns on low ground when the sea comes.
- **Static.** Jammer truck that protects your army. Enemy drones near it crash, and half of the guided missiles fired at units near it miss. No weapon.
  - F, Full Power: Jams +50% further for 8 seconds.
  - Strong against: Drones, missiles.
  - Weak against: Tanks, vehicles, soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Coil Crawler.** A tank that shoots lightning. The lightning jumps on to two more enemies beside the target.
  - Lightning: 120 energy every 2.6 s, 46 m. Damage a second: 35 to infantry, 46 to light vehicles, 58 to tanks, 46 to ships.
  - Strong against: Groups of soldiers, groups of vehicles.
  - Weak against: Artillery, snipers.
  - Sea: Drowns on low ground when the sea comes.
- **Colossus.** A huge, slow tank with guns against the ground and against aircraft. You can have only one at a time.
  - Three 180 mm guns: 190 x 3 ap every 4.2 s, 70 m, 3 m blast. Damage a second: 34 to infantry, 136 to light vehicles, 136 to tanks, 136 to ships.
  - Six flak guns: 30 x 6 he every 1.4 s, 70 m. Damage a second: 77 to aircraft.
  - Strong against: Tanks, vehicles, aircraft.
  - Weak against: Bombers, missile soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Magnet Crane.** Pulls one enemy vehicle or ship to itself and holds it for eight seconds. All your units do more damage to it then.
  - Magnet: 60 ap every 14 s, 8 to 62 m. Damage a second: 4 to light vehicles, 4 to tanks, 4 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Artillery, snipers.
  - Sea: Drowns on low ground when the sea comes.
- **Crawling Bastion.** A base that can drive. Unfold it anywhere on land, then you can build around it. You can fold it up and move again. No weapon.
  - Weak against: All enemies.
  - Sea: Drowns on low ground when the sea comes.
- **Gold Crawler.** Truck that brings gold home by itself. Slow, but strong. Drives home when enemies shoot at it.
  - Machine gun: 16 bullet every 0.7 s, 38 m. Damage a second: 23 to infantry, 14 to light vehicles, 6 to tanks, 6 to ships, 23 to aircraft.
  - Strong against: Soldiers.
  - Weak against: Tanks, missile soldiers, aircraft.
  - Sea: Leaves low ground before the sea comes.
- **Domna.** A walking furnace. Its hammer breaks buildings, its slag burns the ground. You can build only one in a match.
  - Burning slag: 560 fire every 5 s, 10 to 74 m, 9 m blast. Damage a second: 168 to infantry, 84 to light vehicles, 39 to tanks, 45 to ships.
  - F, Eruption: Burning rocks fall on the enemy for 5 seconds.
  - Strong against: Buildings, tanks, soldiers.
  - Weak against: Artillery, ships.
  - Sea: Walks everywhere. In deep water its fire goes out..

### Aircraft

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sparrow Drone** | 120 | 4 s | 90 air | 22 m/s | 115 m | Drill Hall | — |
| **Hornets** | 320 | 8 s | 130 air | 18 m/s | 85 m | Airship Mast | — |
| **Iron Zeppelin** | 3,500 | 34 s | 2,900 air | 6 m/s | 100 m | Airship Mast | — |
| **Comet** | 1,500 | 22 s | 840 air | 33 m/s | 95 m | Airship Mast | — |
| **Boar** | 1,500 | 22 s | 1,450 air | 11 m/s | 90 m | Airship Mast | — |
| **Storm Glider** | 1,300 | 19 s | 640 air | 7.5 m/s | 85 m | Airship Mast | — |
| **Humpback** | 1,000 | 16 s | 820 air | 15 m/s | 90 m | Airship Mast | — |

- **Sparrow Drone.** Very cheap scout drone. It sees far, but it flies only for 100 seconds. No weapon.
  - F, Full Sweep: Sees further and finds hidden units for 8 seconds.
  - Weak against: Soldiers with rifles, anti-air, fighters.
- **Hornets.** Four drones that crash into a target and explode. You can use them only once.
  - Explosive charge: 170 ap every 1.2 s, 28 m, 2.5 m blast. Damage a second: 35 to infantry, 142 to light vehicles, 142 to tanks, 142 to ships.
  - F, Jink: Takes half the damage and flies faster for 5 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers with rifles, lasers, jammers.
- **Iron Zeppelin.** Big, slow airship with a lot of health. It drops big bombs on everything near it, by itself. When it falls, it burns what is below.
  - Bomb bay: 320 x 3 he every 6 s, 18 m, 12 m blast. Damage a second: 160 to infantry, 120 to light vehicles, 80 to tanks, 120 to ships.
  - F, Full Steam: Twice as fast for 6 seconds.
  - Strong against: Buildings, groups of soldiers.
  - Weak against: Anti-air, fighters.
- **Comet.** Strong fighter jet with 5 heavy missiles. It shoots down aircraft and protects your base by itself.
  - Heavy air missiles: 150 ap every 1.3 s, 70 m. Damage a second: 115 to aircraft.
  - F, Head-On: Takes 40% less damage and loads faster for 5 seconds.
  - Strong against: All aircraft.
  - Weak against: Anti-air turrets, warships.
- **Boar.** Flying tank with rockets and a lot of health. When it is hurt it lands and repairs itself. On the ground everybody can hit it.
  - Rockets: 52 x 8 he every 6 s, 52 m, 3.5 m blast. Damage a second: 69 to infantry, 52 to light vehicles, 35 to tanks, 52 to ships.
  - F, Set Down: Lands and repairs itself. Easy to hit there.
  - Strong against: Soldiers, vehicles, buildings.
  - Weak against: Fighters, anti-air.
- **Storm Glider.** Flies low and throws lightning that jumps to 2 more enemies.
  - Lightning: 105 energy every 2.6 s, 46 m. Damage a second: 30 to infantry, 40 to light vehicles, 50 to tanks, 40 to ships.
  - F, Full Steam: Twice as fast for 6 seconds.
  - Strong against: Tanks, ships, groups of enemies.
  - Weak against: Anti-air, fighters, long guns.
  - Sea: 50% more damage over water.
- **Humpback.** Large transport helicopter. It carries 6 squads of soldiers or 3 vehicles. No weapon.
  - Weak against: Anti-air turrets, fighters.

### Ships

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Pike** | 1,100 | 18 s | 1,400 hull | 7.6 m/s | 95 m | Dry Dock | Tech Works |
| **Splinter** | 480 | 10 s | 460 hull | 13 m/s | 95 m | Dry Dock | — |
| **Bristler** | 1,200 | 17 s | 1,300 hull | 8 m/s | 115 m | Dry Dock | Drill Hall |
| **Groundswell** | 3,000 | 32 s | 3,300 hull | 5.2 m/s | 90 m | Dry Dock | Tech Works |
| **Oxcart** | 1,000 | 16 s | 2,700 hull | 12.5 m/s | 85 m | Dry Dock | — |

- **Pike.** Submarine. Enemies cannot see it under water. It also has a gun for targets on land.
  - Torpedoes: 260 x 2 ap every 8 s, 62 m. Damage a second: 65 to ships.
  - Deck gun: 72 ap every 1.5 s, 64 m. Damage a second: 12 to infantry, 48 to light vehicles, 48 to tanks, 48 to ships.
  - F, Silent Running: Hard to find for 10 seconds. Slow and cannot shoot.
  - Strong against: Ships.
  - Weak against: Warships, scout drones.
  - Sea: Can hide only in deep water.
- **Splinter.** Small, fast missile boat. Good in groups against big ships.
  - Ship missiles: 110 x 2 ap every 6 s, 74 m. Damage a second: 9 to infantry, 37 to light vehicles, 37 to tanks, 37 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Dovecote, Groundswell, tanks.
  - Weak against: Coxswain, turrets, drones.
  - Sea: Stops when the water is gone.
- **Bristler.** Shoots down aircraft, drones and missiles near it. It protects your other ships.
  - Forty barrels: 17 x 8 he every 1.5 s, 95 m. Damage a second: 54 to aircraft.
  - Strong against: Aircraft, drones, missiles.
  - Weak against: Ships, submarines.
  - Sea: Stops when the water is gone.
- **Groundswell.** Big, slow gun ship. It destroys bases from far away. Its star shell shows it where to shoot.
  - 305 mm guns: 175 x 4 he every 9 s, 28 to 110 m, 6 m blast. Damage a second: 78 to infantry, 58 to light vehicles, 39 to tanks, 58 to ships.
  - F, Star Shell: Lights up the nearest enemy building for 12 seconds.
  - Strong against: Turrets, buildings, soldiers.
  - Weak against: Submarines, small boats, bombers.
  - Sea: Stay in deep water. It can shoot from there at any time.
- **Oxcart.** Large landing ship. It carries 10 squads of soldiers or 5 vehicles, and puts them on any beach. No weapon.
  - Weak against: Ships, turrets, aircraft.
  - Sea: Sits on the ground when the water is gone.

### Buildings

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Command Bastion** | 3,500 | 65 s | 6,000 heavy | — | 140 m | Command Bastion | Foundry |
| **Heat Plant** | 650 | 16 s | 2,000 heavy | — | 60 m | Command Bastion | — |
| **Extractor Bunker** | 1,350 | 22 s | 3,200 heavy | — | 60 m | Command Bastion | — |
| **Drill Hall** | 450 | 15 s | 2,200 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Foundry** | 1,750 | 32 s | 3,700 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Dry Dock** | 1,550 | 30 s | 3,500 hull | — | 60 m | Command Bastion | Heat Plant |
| **Tech Works** | 1,050 | 26 s | 2,400 heavy | — | 100 m | Command Bastion | Foundry |
| **Airship Mast** | 1,300 | 28 s | 2,400 heavy | — | 100 m | Command Bastion | Tech Works |
| **Gold Smelter** | 1,500 | 24 s | 2,800 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Oil Works** | 1,300 | 26 s | 1,900 heavy | — | 60 m | Command Bastion | Heat Plant |
| **Casting Pit** | 2,000 | 40 s | 4,000 heavy | — | 70 m | Command Bastion | Tech Works |

- **Command Bastion.** Your main building. It lets you build all other buildings and earns a little money. Stronger than the NATO one.
  - Weak against: Engineers, bombers, artillery.
- **Heat Plant.** Makes power for your base. Without enough power, everything works at half speed and some defences stop.
  - Weak against: Fast vehicles, bombers, artillery.
- **Extractor Bunker.** Earns money all the time. Build it on a vent that you hold. Stronger than the NATO one.
  - Weak against: Fast vehicles, engineers.
- **Drill Hall.** Trains soldiers. Also heals soldiers who stand near it.
  - Weak against: Tanks, bombers, artillery.
- **Foundry.** Builds tanks and vehicles. Also repairs vehicles that stand near it.
  - Weak against: Engineers, bombers, artillery.
- **Dry Dock.** Builds ships and hovercraft, and repairs them. Also finds hidden submarines within 45 m.
  - Weak against: Tanks, submarines, bombers.
- **Tech Works.** Unlocks stronger units and buildings: heavy tanks, submarines, the airship mast and big weapons.
  - Weak against: Bombers, artillery.
- **Airship Mast.** Builds drones, fighters and the Iron Zeppelin. It has places for 2 fighters, where they land, reload and are repaired.
  - Weak against: Bombers, artillery.
- **Gold Smelter.** Gold trucks bring their gold here. One truck comes with it. Build it close to the gold.
  - Weak against: Engineers, bombers, artillery.
- **Oil Works.** Earns money all the time, without a vent. Each extra one in the same base earns less. When it is destroyed, it explodes.
  - Weak against: Engineers, bombers, artillery.
- **Casting Pit.** Builds the Domna. Everybody hears it and can see it.
  - Weak against: Bombers, artillery, tanks.
  - Sea: Needs dry ground or sea legs..

### Defences

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Pillbox** | 850 | 17 s | 2,300 heavy | — | 75 m | Command Bastion | Heat Plant |
| **Flak Tower** | 950 | 17 s | 1,700 heavy | — | 110 m | Command Bastion | Drill Hall |
| **Storm Coil** | 1,050 | 18 s | 1,500 heavy | — | 75 m | Command Bastion | Tech Works |
| **Siege Mortar** | 1,800 | 24 s | 1,300 heavy | — | 60 m | Command Bastion | Tech Works |
| **Fire Gate** | 600 | 10 s | 1,500 heavy | — | 50 m | Command Bastion | Drill Hall |

- **Pillbox.** Gun in a strong bunker. It works without power.
  - 88 mm gun: 150 ap every 2.2 s, 62 m. Damage a second: 17 to infantry, 68 to light vehicles, 68 to tanks, 68 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Artillery.
- **Flak Tower.** Turret that shoots down aircraft. It also stops missiles and rockets that fly near it. Needs power.
  - Flak guns: 30 x 4 he every 1.2 s, 90 m. Damage a second: 60 to aircraft.
  - Strong against: All aircraft.
  - Weak against: Soldiers, tanks, artillery.
- **Storm Coil.** Lightning tower. Its lightning hits one enemy and jumps to 3 more. Put Sappers beside it: then it reaches further and needs no power.
  - Lightning: 125 energy every 2.8 s, 62 m. Damage a second: 33 to infantry, 45 to light vehicles, 56 to tanks, 45 to ships.
  - Strong against: Groups of vehicles, groups of tanks.
  - Weak against: Artillery.
- **Siege Mortar.** Very big gun that reaches 185 m. Another unit has to see the target for it.
  - 320 mm shells: 420 he every 11 s, 50 to 185 m, 9 m blast. Damage a second: 38 to infantry, 29 to light vehicles, 19 to tanks, 29 to ships.
  - Strong against: Buildings, groups of slow units.
  - Weak against: Fast vehicles.
- **Fire Gate.** Cheap wall of fire. Burns everybody who comes close. Put it at a ramp or a road.
  - Jets of flame: 42 fire every 0.5 s, 26 m, 5 m blast. Damage a second: 126 to infantry, 63 to light vehicles, 29 to tanks, 34 to ships.
  - Strong against: Soldiers.
  - Weak against: Tanks, artillery.

## Upgrades

Bought once, and all units of that page of the build menu have it. How they work: [rules.md](rules.md#upgrades).

| | Whose | Price | Time | What it does |
| --- | --- | --- | --- | --- |
| **Arc Rounds** | NATO | 1,000 | 30 s | Hits of vehicles jump to one more enemy close by |
| **Shield Packs** | NATO | 1,000 | 30 s | Soldiers carry a shield. It comes back when nobody hits them |
| **Water Jets** | NATO | 1,000 | 30 s | Ships and hovercraft are 14% faster |
| **Fire Shells** | Soviet Union | 1,000 | 30 s | The ground burns where shots of vehicles land |
| **Blast Plates** | Soviet Union | 1,000 | 30 s | The first 4 hard hits on a tank do 65% less |
| **Swim Vests** | Soviet Union | 700 | 30 s | Soldiers shoot while they swim and are as fast as on land |
| **Sky Flares** | United States | 1,200 | 30 s | Flares: for 2 s no shot hits. Ready again after 9 s |
| **Marker Shells** | France | 800 | 30 s | Units hit by a vehicle take 25% more damage |
| **Repair Arms** | Germany | 1,000 | 30 s | Vehicles repair themselves all the time and also in battle |
| **Salt Shells** | Pakistan | 1,000 | 30 s | Units hit by a vehicle are 45% slower and take 15% more damage |
| **Dust Wheels** | Ukraine | 1,000 | 30 s | Light vehicles raise dust: 28% of shots at them miss |
| **Shock Shells** | Russia | 900 | 30 s | Shots of tanks hurt every enemy within 7 m of the target |
| **Spare Parts** | China | 1,000 | 30 s | A lost vehicle gives 20% of its price back |
| **Sun Dishes** | Egypt | 1,000 | 30 s | Units hit by a vehicle shoot 40% slower |
| **Leaf Nets** | North Korea | 800 | 30 s | Vehicles that stand still are hard to see. First shot: +80% damage |
| **Wing Drones** | Iran | 1,000 | 30 s | A small drone flies beside each vehicle and shoots too |

## Only one country has it

What a country has besides that of its union, or instead of it. Where a building is named, the one of its own union with the same task is meant.

### United States

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Ghost Bomber** | 1,300 | 27 s | 600 air | 36 m/s | 90 m | Airfield | — |
| **Pulse Array** | 900 | 18 s | 1,300 heavy | — | 85 m | Harbour Command | Radar Uplink |
| **Exo Ranger** | 650 | 13 s | 700 infantry | 4.6 m/s | 80 m | Barracks | Radar Uplink |
| **Longhorn** | 1,500 | 20 s | 1,100 heavy | 6.2 m/s | 95 m | War Hangar | Radar Uplink |
| **Sky Carrier** | 4,200 | 42 s | 3,000 air | 7 m/s | 120 m | Airfield | — |
| **Arrow** | 2,400 | 28 s | 420 air | 76 m/s | 110 m | Airfield | — |
| **Beeline** | 3,000 | 25 s | 1,900 hull | 7.4 m/s | 110 m | Naval Yard | Radar Uplink |

- **Ghost Bomber.** Stealth bomber with 2 heavy bombs. Enemies see it only when it is very close or drops its bombs.
  - Guided bombs: 340 he every 0.9 s, 48 m, 7 m blast. Damage a second: 378 to infantry, 283 to light vehicles, 189 to tanks, 283 to ships.
  - F, Low Pass: Next bombs +50% damage. Takes more damage.
  - Strong against: Buildings, ships.
  - Weak against: Anti-air, fighters.
- **Pulse Array.** Switches off vehicles, ships, drones and buildings for 4 seconds. It does little damage, so build guns beside it. Needs power.
  - Pulse: 85 energy every 7 s, 70 m, 9 m blast. Damage a second: 12 to light vehicles, 15 to tanks, 12 to ships, 9 to aircraft.
  - Strong against: Tanks, vehicles, ships.
- **Exo Ranger.** Soldiers in armoured suits with a cannon. They jump over cliffs and walls, up to 36 m.
  - Shoulder cannon: 100 he every 1.9 s, 54 m. Damage a second: 53 to infantry, 39 to light vehicles, 26 to tanks, 39 to ships.
  - Strong against: Soldiers, vehicles.
  - Weak against: Tanks, lightning.
  - Sea: Can jump over narrow water.
- **Longhorn.** Its shot flies very far and goes through all enemies in a line. It has to stand and charge for two seconds first.
  - Rail gun: 300 ap every 5 s, 82 m, 4 m blast. Damage a second: 15 to infantry, 60 to light vehicles, 60 to tanks, 60 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Fast vehicles, soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Sky Carrier.** An airfield that flies. Its 4 small jets attack by themselves, come back to load, and lost ones are built again. You can have only one.
  - Deck guns: 20 x 4 he every 1.3 s, 62 m. Damage a second: 37 to aircraft.
  - Strong against: Aircraft, tanks, buildings.
  - Weak against: Many fighters, many anti-air turrets.
- **Arrow.** The fastest plane. Half of all shots miss it. It drops one very big bomb and shows you everything under its way for 12 seconds.
  - Arrow bomb: 760 he every 1 s, 60 m, 9 m blast. Damage a second: 760 to infantry, 570 to light vehicles, 380 to tanks, 570 to ships.
  - Strong against: Buildings, turrets.
  - Weak against: Units that move, many anti-air turrets.
- **Beeline.** Heavy ship with a line gun. The shot goes through everything in its way. It must charge first.
  - Line gun: 270 ap every 8 s, 124 m, 4 m blast. Damage a second: 8 to infantry, 34 to light vehicles, 34 to tanks, 34 to ships.
  - Strong against: Tanks, ships, turrets.
  - Weak against: Splinter, submarines, bombers.
  - Sea: Stay in deep water. It can shoot from there at any time.

### France

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Gun Truck** | 1,100 | 18 s | 620 light | 9.5 m/s | 80 m | War Hangar | Radar Uplink |
| **Vanishing Gun** | 1,800 | 19 s | 1,700 heavy | — | 80 m | Harbour Command | War Hangar |
| **Blade Dancer** | 500 | 12 s | 760 infantry | 5.4 m/s | 75 m | Barracks | Radar Uplink |
| **Cuirassier** | 950 | 15 s | 1,000 light | 10.5 m/s | 95 m | War Hangar | Radar Uplink |
| **Swallow** | 1,350 | 22 s | 500 air | 42 m/s | 100 m | Airfield | — |
| **Ricochet** | 850 | 16 s | 1,000 hull | 15 m/s | 100 m | Naval Yard | Radar Uplink |

- **Gun Truck.** Artillery that shoots 100 m far. It must stop to shoot, and another unit has to see the target.
  - 155 mm guided shells: 200 x 3 he every 8.5 s, 26 to 100 m, 6 m blast. Damage a second: 71 to infantry, 53 to light vehicles, 35 to tanks, 53 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Soldiers, buildings.
  - Weak against: Fast vehicles.
  - Sea: Drowns on low ground when the sea comes.
- **Vanishing Gun.** Strong gun that hides under the ground. Enemies cannot see it until it shoots. Needs power.
  - 190 mm shells: 220 ap every 5.5 s, 14 to 84 m. Damage a second: 10 to infantry, 40 to light vehicles, 40 to tanks, 40 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers.
- **Blade Dancer.** Fighter with an energy sword. Runs very fast at the enemy and must get close to hit.
  - Blade of light: 172 energy every 0.9 s, 5 m. Damage a second: 143 to infantry, 191 to light vehicles, 239 to tanks, 191 to ships.
  - F, Lunge: Fast attack. Bullets do little for 2.5 seconds.
  - Strong against: Tanks, vehicles.
  - Weak against: Fire, turrets, groups of soldiers.
  - Sea: Can swim, but slowly.
- **Cuirassier.** Fast, with a big gun. Its ability lets it shoot three times as fast for four seconds.
  - 105 mm gun: 134 ap every 2.2 s, 58 m. Damage a second: 15 to infantry, 61 to light vehicles, 61 to tanks, 61 to ships.
  - F, Second Magazine: Fires 3 times as fast for 4 seconds.
  - Strong against: Tanks, vehicles.
  - Weak against: Missile soldiers, turrets.
  - Sea: Drowns on low ground when the sea comes.
- **Swallow.** Light jet for the air and the ground. Its flares stop one missile every 5 seconds.
  - Swallow missiles: 145 ap every 1 s, 62 m. Damage a second: 36 to infantry, 145 to light vehicles, 145 to tanks, 145 to ships, 145 to aircraft.
  - F, Afterburner: 60% faster for 5 seconds.
  - Strong against: Aircraft, tanks, vehicles.
  - Weak against: Two fighters at once, guns of ships.
- **Ricochet.** The fastest ship. It rises on wings when it sails, and torpedoes pass below it. Do not let it stop.
  - Skipping guns: 63 x 3 he every 2.2 s, 60 m. Damage a second: 86 to infantry, 64 to light vehicles, 43 to tanks, 64 to ships, 52 to aircraft.
  - Strong against: Vehicles, soldiers, Coxswain.
  - Weak against: Tanks, turrets, bombers.
  - Sea: Stops when the water is gone.

### Germany

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Panther** | 1,260 | 21 s | 1,300 heavy | 6.5 m/s | 90 m | War Hangar | Radar Uplink |
| **Iron Watch** | 1,850 | 24 s | 2,500 heavy | — | 85 m | Harbour Command | Radar Uplink |
| **Shield Bearer** | 440 | 11 s | 620 infantry | 3.6 m/s | 65 m | Barracks | — |
| **Workshop Walker** | 1,000 | 17 s | 850 light | 6 m/s | 75 m | War Hangar | Radar Uplink |
| **Field Turret** | 250 | 0 s | 420 light | — | 70 m |  | — |
| **Night Owl** | 1,650 | 26 s | 600 air | 33 m/s | 90 m | Airfield | — |
| **Seawall** | 1,500 | 24 s | 2,000 hull | 6.4 m/s | 85 m | Naval Yard | Radar Uplink |

- **Panther.** A strong tank, but expensive. It shoots down one guided missile every 9 seconds.
  - 130 mm cannon: 168 ap every 2.6 s, 58 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - F, Lock Down: +40% range but cannot move.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Missile soldiers, large groups, bombers.
  - Sea: Drowns on low ground when the sea comes.
- **Iron Watch.** Strong turret with 4 guns. It also shoots down missiles, rockets and drones, and it repairs itself. Needs power.
  - Four 57 mm guns: 56 x 4 ap every 2.2 s, 70 m. Damage a second: 25 to infantry, 102 to light vehicles, 102 to tanks, 102 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Artillery, lightning.
- **Shield Bearer.** Walks in front with a big shield. Friends behind take much less damage from the front.
  - Riot gun: 54 he every 1.3 s, 32 m. Damage a second: 42 to infantry, 31 to light vehicles, 21 to tanks, 31 to ships.
  - Strong against: Soldiers.
  - Weak against: Bombers, artillery, fire.
  - Sea: Can swim, but slowly and without shooting.
- **Workshop Walker.** Repairs all your vehicles near it, even in a fight. Its ability puts up a small gun for 50 seconds. It has no weapon.
  - F, Field Turret: Builds a small gun for 50 seconds.
  - Weak against: All enemies.
  - Sea: Drowns on low ground when the sea comes.
- **Field Turret.** A small gun that a Workshop Walker has put up. It is gone after 50 seconds.
  - Field gun: 34 he every 0.7 s, 52 m. Damage a second: 49 to infantry, 36 to light vehicles, 24 to tanks, 36 to ships, 29 to aircraft.
  - Strong against: Soldiers, vehicles, drones.
  - Weak against: Artillery, tanks.
  - Sea: Stops when the sea comes.
- **Night Owl.** Bomber that turns its engine off and glides in. Enemies see it only from 42 m away, until the bombs fall.
  - Silent bombs: 420 he every 0.9 s, 46 m, 7.5 m blast. Damage a second: 467 to infantry, 350 to light vehicles, 233 to tanks, 350 to ships.
  - Strong against: Buildings, turrets.
  - Weak against: Radar, scouts, fighters.
- **Seawall.** Carries a dome of energy. The dome stops shots at all ships and units under it.
  - Rail of guns: 52 he every 0.9 s, 52 m. Damage a second: 58 to infantry, 43 to light vehicles, 29 to tanks, 43 to ships, 35 to aircraft.
  - Strong against: Drones, soldiers.
  - Weak against: Submarines, bombers, tanks.
  - Sea: Stops when the water is gone.

### Pakistan

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Markhor** | 1,260 | 17 s | 620 light | 8.5 m/s | 110 m | War Hangar | Radar Uplink |
| **Crystal Spire** | 650 | 13 s | 2,300 heavy | — | 50 m | Harbour Command | Barracks |
| **Summit Guard** | 400 | 10 s | 320 infantry | 4 m/s | 85 m | Barracks | — |
| **Indus** | 1,400 | 20 s | 1,250 heavy | 6.2 m/s | 85 m | War Hangar or Naval Yard | Radar Uplink |
| **Lammergeier** | 1,600 | 21 s | 540 air | 27 m/s | 105 m | Airfield | — |
| **Saltkeep** | 2,700 | 26 s | 3,200 hull | 4.4 m/s | 85 m | Naval Yard | Radar Uplink |

- **Markhor.** Anti-air truck that protects your army. It shoots down aircraft, and it can stop missiles and rockets near it.
  - Shield missiles: 62 x 4 ap every 3 s, 65 m. Damage a second: 83 to aircraft.
  - Strong against: All aircraft, missiles.
  - Weak against: Tanks, vehicles, soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Crystal Spire.** Slows down all enemies within 38 m and gives back a third of the damage it takes. It has no gun, so build turrets beside it.
  - Weak against: Artillery, ships.
- **Summit Guard.** Mountain soldiers. They climb cliffs. Enemies they hit take 25% more damage from everybody for 6 seconds.
  - Marking rifles: 44 bullet every 1.6 s, 64 m. Damage a second: 28 to infantry, 16 to light vehicles, 7 to tanks, 7 to ships, 28 to aircraft.
  - Strong against: Soldiers.
  - Weak against: Tanks, artillery.
  - Sea: Can swim, but slowly and without shooting.
- **Indus.** A heavy tank that can swim. In the water it is slow and easier to destroy.
  - 125 mm cannon: 140 ap every 2.5 s, 55 m. Damage a second: 14 to infantry, 56 to light vehicles, 56 to tanks, 56 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Warships.
  - Sea: Drives on land and swims in the sea.
- **Lammergeier.** Fighter that can lift a small vehicle. It drops enemies into the sea, or carries your own where you want.
  - Vulture missiles: 105 ap every 1.3 s, 64 m. Damage a second: 81 to aircraft.
  - F, Let Go: Drops the vehicle here.
  - Strong against: Aircraft, light vehicles.
  - Weak against: Anti-air turrets, fighters.
  - Sea: Vehicles that it drops into deep water drown.
- **Saltkeep.** Slow fort. At low water it sits on the ground, takes half damage and shoots faster.
  - Keep guns: 130 x 2 he every 4 s, 78 m, 3 m blast. Damage a second: 65 to infantry, 49 to light vehicles, 32 to tanks, 49 to ships.
  - Strong against: Soldiers, turrets, buildings.
  - Weak against: Bombers, submarines, artillery.
  - Sea: Let it lie on low ground at low water. It is strongest there.

### Ukraine

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Steppe Raider** | 720 | 9 s | 385 light | 14.5 m/s | 105 m | War Hangar | — |
| **Windmill Coil** | 900 | 17 s | 1,200 heavy | — | 110 m | Harbour Command | Barracks |
| **Wind Rider** | 380 | 10 s | 620 infantry | 9.5 m/s | 90 m | Barracks | — |
| **Wagon Fort** | 650 | 12 s | 1,200 light | 7.6 m/s | 80 m | War Hangar | Radar Uplink |
| **Stork** | 750 | 13 s | 420 air | 13 m/s | 90 m | Airfield | — |
| **Hearthlight** | 1,150 | 20 s | 1,500 hull | 6.8 m/s | 110 m | Naval Yard | Radar Uplink |

- **Steppe Raider.** Very fast pickup with guided missiles. It repairs itself when it is not under fire. Weak against buildings.
  - Guided missiles: 141 ap every 3.5 s, 58 m. Damage a second: 10 to infantry, 40 to light vehicles, 40 to tanks, 40 to ships; to buildings only 70%.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Soldiers with rifles, turrets.
  - Sea: Drowns on low ground when the sea comes.
- **Windmill Coil.** Lightning tower that makes 20 power for your base. Its lightning jumps from one enemy to 2 more.
  - Lightning: 150 energy every 2.6 s, 66 m. Damage a second: 43 to infantry, 58 to light vehicles, 72 to tanks, 58 to ships.
  - Strong against: Groups of vehicles, groups of tanks.
  - Weak against: Artillery.
- **Wind Rider.** Two soldiers on fast electric bikes. They throw bombs while they drive.
  - Thrown charge: 170 he every 2.6 s, 26 m, 3.5 m blast. Damage a second: 65 to infantry, 49 to light vehicles, 33 to tanks, 49 to ships.
  - Strong against: Soldiers, vehicles.
  - Weak against: Turrets, tanks.
  - Sea: Very slow in the water.
- **Wagon Fort.** Wagons that stand close together protect each other and the soldiers beside them. Only direct shots do less.
  - Wagon guns: 50 he every 0.9 s, 46 m. Damage a second: 56 to infantry, 42 to light vehicles, 28 to tanks, 42 to ships, 33 to aircraft.
  - Strong against: Soldiers, vehicles, drones.
  - Weak against: Artillery, bombers.
  - Sea: Drowns on low ground when the sea comes.
- **Stork.** Helper plane. It lands beside your army and repairs everybody near it. Its crate of ammunition makes friends load faster. No weapon.
  - F, Drop Crate: Friends nearby load 30% faster for 30 seconds.
  - Weak against: All enemies.
  - Sea: Can land on water too.
- **Hearthlight.** Repairs ships near it. When it lies near your base, it also gives the base 45 power.
  - Weak against: All ships, submarines, bombers.
  - Sea: Stops when the water is gone.

### Russia

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Furnace** | 1,200 | 20 s | 1,250 heavy | 6 m/s | 75 m | War Hangar | Radar Uplink |
| **Winter Tower** | 1,100 | 16 s | 1,800 heavy | — | 70 m | Command Bastion | Drill Hall |
| **Frost Walker** | 500 | 12 s | 720 infantry | 3.8 m/s | 65 m | Barracks | Radar Uplink |
| **Icebreaker** | 1,250 | 20 s | 1,650 heavy | 5.6 m/s | 80 m | War Hangar | Radar Uplink |
| **Blizzard** | 1,550 | 26 s | 800 air | 31 m/s | 90 m | Airfield | — |
| **Black Ice** | 1,500 | 23 s | 3,400 hull | 6 m/s | 90 m | Naval Yard | Radar Uplink |

- **Furnace.** Fires 8 fire rockets at short range. It must stop to shoot.
  - Furnace rockets: 98 x 8 fire every 7 s, 12 to 50 m, 8 m blast. Damage a second: 168 to infantry, 84 to light vehicles, 39 to tanks, 45 to ships.
  - F, Wall of Fire: Burns for 12 seconds. Your own units can cross it.
  - Strong against: Soldiers, buildings.
  - Weak against: Artillery, missile soldiers.
  - Sea: Drowns on low ground when the sea comes.
- **Winter Tower.** Freezes enemies. They get slower and slower, then they stop completely and take more damage. Needs power.
  - Stream of cold: 22 energy every 0.5 s, 48 m, 4 m blast. Damage a second: 33 to infantry, 44 to light vehicles, 55 to tanks, 44 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Artillery.
- **Frost Walker.** Soldier with a freezing gun. Enemies get slower and then stop. He can walk over water.
  - Gun of cold: 24 energy every 0.5 s, 32 m, 3.5 m blast. Damage a second: 36 to infantry, 48 to light vehicles, 60 to tanks, 48 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Fire, snipers.
  - Sea: Walks and shoots on the water too.
- **Icebreaker.** Makes a road of ice over shallow sea. Your tanks and soldiers can follow it for 50 seconds. Its gun slows enemies down.
  - Frost cannon: 125 energy every 2.4 s, 50 m. Damage a second: 39 to infantry, 52 to light vehicles, 65 to tanks, 52 to ships.
  - Strong against: Tanks, vehicles.
  - Weak against: Fire.
  - Sea: Drives on land and on water.
- **Blizzard.** Bomber with 2 cold bombs. They leave a field of ice for 18 seconds. Enemies on it get slow and then freeze.
  - Frost bombs: 310 he every 0.9 s, 46 m, 8 m blast. Damage a second: 344 to infantry, 258 to light vehicles, 172 to tanks, 258 to ships.
  - F, Low Pass: Next bombs +50% damage. Takes more damage.
  - Strong against: Groups of units, turrets.
  - Weak against: Fighters, anti-air.
- **Black Ice.** Ice grows on enemy ships near it until they cannot move. Keep it close to them.
  - Ice lance: 280 energy every 2.6 s, 62 m. Damage a second: 81 to infantry, 108 to light vehicles, 135 to tanks, 108 to ships.
  - Strong against: Splinter, Coxswain, other ships.
  - Weak against: Groundswell, bombers, tanks.
  - Sea: Stops when the water is gone.

### China

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Carrier Hunter** | 1,300 | 20 s | 620 light | 7.5 m/s | 80 m | War Hangar | Radar Uplink |
| **Firework Battery** | 900 | 15 s | 1,400 heavy | — | 85 m | Command Bastion | Drill Hall |
| **Thunder Drummer** | 450 | 12 s | 360 infantry | 3.8 m/s | 60 m | Barracks | Radar Uplink |
| **Clay Guard** | 1,100 | 16 s | 1,500 light | 4.6 m/s | 75 m | War Hangar | Radar Uplink |
| **Dragon Kite** | 1,750 | 26 s | 980 air | 34 m/s | 95 m | Airfield | — |
| **Ninelink** | 1,900 | 27 s | 1,500 hull | 7.2 m/s | 90 m | Naval Yard | Radar Uplink |
| **Link** | 400 | 0 s | 560 hull | 8.4 m/s | 85 m |  | — |

- **Carrier Hunter.** Fires one very strong missile, 135 m far. Another unit has to see the target. It needs 12 seconds to reload.
  - Hypersonic missile: 780 ap every 12 s, 35 to 135 m. Damage a second: 65 to light vehicles, 65 to tanks, 65 to ships.
  - Strong against: Ships, tanks.
  - Weak against: Fast vehicles.
  - Sea: Drowns on low ground when the sea comes.
- **Firework Battery.** Fires 16 small rockets at once, at the ground and into the sky. Needs power.
  - Firework rockets: 26 x 16 he every 9 s, 8 to 82 m, 3.5 m blast. Damage a second: 46 to infantry, 35 to light vehicles, 23 to tanks, 35 to ships, 28 to aircraft.
  - Strong against: Groups of soldiers, aircraft.
  - Weak against: Tanks, ships.
- **Thunder Drummer.** Makes your units near him move and shoot 25% faster. No weapon.
  - Weak against: All enemies.
  - Sea: Can swim, but slowly.
- **Clay Guard.** Three walking robots. Nobody can take them over, and tanks cannot drive over them.
  - Clay crossbows: 126 he every 2.2 s, 52 m. Damage a second: 57 to infantry, 43 to light vehicles, 29 to tanks, 43 to ships.
  - Strong against: Vehicles, soldiers.
  - Weak against: Artillery.
  - Sea: Swims slowly and cannot shoot in deep water.
- **Dragon Kite.** Seven small jets that fly as one long dragon. Each jet that falls makes it shorter and weaker.
  - Guns of the dragon: 22 x 7 he every 0.7 s, 44 m. Damage a second: 220 to infantry, 165 to light vehicles, 110 to tanks, 165 to ships, 132 to aircraft.
  - F, Afterburner: 60% faster for 5 seconds.
  - Strong against: Soldiers, vehicles, aircraft.
  - Weak against: Flak, guns that hit many at once.
- **Ninelink.** Long ship of three parts. When it breaks, the three parts sail on and fight.
  - Chain of guns: 48 x 6 he every 3 s, 68 m. Damage a second: 96 to infantry, 72 to light vehicles, 48 to tanks, 72 to ships.
  - Strong against: Vehicles, soldiers, ships.
  - Weak against: Submarines, bombers, artillery.
  - Sea: Stops when the water is gone.
- **Link.** One part of a broken Ninelink. It sails and shoots by itself.
  - Link gun: 42 x 2 he every 3 s, 68 m. Damage a second: 28 to infantry, 21 to light vehicles, 14 to tanks, 21 to ships.
  - Strong against: Vehicles, soldiers.
  - Weak against: Submarines, tanks.
  - Sea: Stops when the water is gone.

### Egypt

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Crossing Rig** | 750 | 16 s | 800 light | 8 m/s | 80 m | War Hangar or Naval Yard | — |
| **Pharos** | 1,750 | 22 s | 1,800 heavy | — | 170 m | Command Bastion | Tech Works |
| **Sand Conjurer** | 500 | 12 s | 240 infantry | 3.8 m/s | 75 m | Barracks | Radar Uplink |
| **Sun Chariot** | 750 | 12 s | 660 light | 16 m/s | 100 m | War Hangar | — |
| **Solar Ibis** | 1,100 | 20 s | 360 air | 14 m/s | 185 m | Airfield | — |
| **Noonday** | 1,900 | 25 s | 2,050 hull | 5.2 m/s | 95 m | Naval Yard | Radar Uplink |

- **Crossing Rig.** Repairs buildings, vehicles and ships, and captures enemy buildings that are badly damaged. Tanks beside it do not drown while it stands still. No weapon.
  - F, Field Workshop: Repairs all nearby for 8 seconds.
  - Weak against: All enemies.
  - Sea: Drives on land and on water.
- **Pharos.** Lighthouse with a burning beam. The longer it stays on one enemy, the more damage it does. It also sees 170 m far. Needs power.
  - Burning mirror: 24 energy every 0.5 s, 80 m. Damage a second: 36 to infantry, 48 to light vehicles, 60 to tanks, 48 to ships.
  - Strong against: Tanks, ships.
  - Weak against: Groups of small units.
- **Sand Conjurer.** Makes a sandstorm for 18 seconds. It hides your units and slows down enemies. No weapon.
  - F, Sandstorm: Hides all units nearby for 18 seconds.
  - Weak against: All enemies.
  - Sea: The storm is only half as wide over water.
- **Sun Chariot.** Very fast. It shoots while it drives, and the ground burns where its beam hits.
  - Beam of the sun: 35 energy every 0.6 s, 40 m. Damage a second: 44 to infantry, 58 to light vehicles, 73 to tanks, 58 to ships.
  - Strong against: Soldiers, vehicles.
  - Weak against: Turrets, tanks.
  - Sea: Drowns on low ground when the sea comes.
- **Solar Ibis.** Flies very high in a circle and sees far. Enemies in its light take more damage, and your Pharos hits harder. No weapon.
  - Strong against: Hidden units.
  - Weak against: Fighters, anti-air missiles.
- **Noonday.** Burns one target with a mirror. The longer it burns the same target, the more it hurts.
  - Noon mirror: 46 energy every 0.5 s, 82 m. Damage a second: 69 to infantry, 92 to light vehicles, 115 to tanks, 92 to ships.
  - Strong against: Ships, tanks, turrets.
  - Weak against: Splinter, drones, bombers.
  - Sea: Stops when the water is gone.

### North Korea

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sea Tigers** | 790 | 11 s | 430 light | 14 m/s | 100 m | War Hangar or Naval Yard | — |
| **Tunnel Gun** | 1,000 | 17 s | 2,600 heavy | — | 70 m | Command Bastion | Drill Hall |
| **Mole** | 500 | 12 s | 520 infantry | 4 m/s | 60 m | Barracks | Radar Uplink |
| **Turtle** | 1,400 | 19 s | 1,900 heavy | 5 m/s | 65 m | War Hangar or Naval Yard | Radar Uplink |
| **Night Crane** | 750 | 12 s | 330 air | 19 m/s | 80 m | Airfield | — |
| **Night Net** | 1,000 | 17 s | 1,000 hull | 8.4 m/s | 95 m | Naval Yard | Radar Uplink |
| **Snare** | 50 | 0 s | 160 hull | 0.04 m/s | 16 m |  | — |

- **Sea Tigers.** Fast boat that also drives on land. Enemies see it only when it is close or shoots.
  - Boarding guns and charges: 81 he every 1.2 s, 46 m. Damage a second: 68 to infantry, 51 to light vehicles, 34 to tanks, 51 to ships.
  - F, Surge Boost: 60% faster for 4 seconds.
  - Strong against: Buildings, soldiers, ships.
  - Weak against: Tanks, turrets.
  - Sea: Drives on land and on water.
- **Tunnel Gun.** Gun with a tunnel. Build two: soldiers can walk into one and come out of the other.
  - 105 mm gun: 150 ap every 2.3 s, 64 m. Damage a second: 16 to infantry, 65 to light vehicles, 65 to tanks, 65 to ships.
  - Strong against: Tanks, vehicles, ships.
  - Weak against: Engineers, artillery.
- **Mole.** Soldiers who dig under the ground and come up behind the enemy. Good for breaking buildings.
  - Digging charge: 140 he every 2 s, 24 m, 3 m blast. Damage a second: 70 to infantry, 52 to light vehicles, 35 to tanks, 52 to ships.
  - Strong against: Buildings, soldiers.
  - Weak against: Turrets, tanks.
  - Sea: Cannot dig under water.
- **Turtle.** Takes little damage while its shell is closed. It opens to burn all enemies around it.
  - Flames on all sides: 52 fire every 0.5 s, 24 m, 6 m blast. Damage a second: 156 to infantry, 78 to light vehicles, 36 to tanks, 42 to ships.
  - Strong against: Groups of soldiers, groups of vehicles.
  - Weak against: Artillery, tanks.
  - Sea: Drives on land and swims in the sea.
- **Night Crane.** Two cheap old biplanes with small bombs. They fly low, and hills hide them. Enemies see them only from 36 m away.
  - Hand bombs: 190 x 2 he every 1.4 s, 24 m, 6 m blast. Damage a second: 271 to infantry, 204 to light vehicles, 136 to tanks, 204 to ships.
  - Strong against: Vehicles, buildings.
  - Weak against: Soldiers with rifles, turrets.
- **Night Net.** Hidden torpedo ship. It lays snares that hold the next enemy ship for 6 seconds.
  - Night torpedoes: 230 ap every 5 s, 58 m. Damage a second: 46 to ships.
  - F, Lay Snare: Leaves a snare behind that holds the next enemy ship.
  - Strong against: Big ships.
  - Weak against: Coxswain, tanks, drones.
  - Sea: Stops when the water is gone.
- **Snare.** Lies in the water and holds the next enemy ship. Shoot it from far away. It is gone after 160 seconds.
  - Snare: 60 ap every 6 s, 9 m. Damage a second: 10 to ships.
  - Strong against: Ships.
  - Weak against: Tanks, soldiers, turrets.

### Iran

| | Price | Time | Health | Speed | Sees | Made by | Needs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Drone Truck** | 850 | 14 s | 460 light | 10.5 m/s | 85 m | War Hangar | Radar Uplink |
| **Falcon Loft** | 1,200 | 18 s | 1,300 heavy | — | 95 m | Command Bastion | Foundry |
| **Falconer** | 660 | 12 s | 280 infantry | 3.8 m/s | 120 m | Barracks | Radar Uplink |
| **Mirror Tank** | 1,180 | 17 s | 1,250 heavy | 6.2 m/s | 85 m | War Hangar | Radar Uplink |
| **Simurgh** | 3,900 | 32 s | 1,300 air | 9.5 m/s | 115 m | Airfield | — |
| **Lenj** | 1,700 | 23 s | 1,700 hull | 6.6 m/s | 95 m | Naval Yard | Radar Uplink |
| **Lenj boat** | 60 | 0 s | 150 hull | 14 m/s | 80 m |  | — |

- **Drone Truck.** Sends 4 attack drones at one target. They fly over cliffs and houses.
  - Attack drones: 118 x 4 he every 7 s, 14 to 88 m. Damage a second: 67 to infantry, 51 to light vehicles, 34 to tanks, 51 to ships.
  - Strong against: Buildings, vehicles.
  - Weak against: Fast vehicles, lasers, jammers.
  - Sea: Drowns on low ground when the sea comes.
- **Falcon Loft.** Home of 5 small attack drones. They attack enemies who come near and fly back to reload. Needs power.
  - Falcon drones: 80 x 5 he every 9 s, 95 m. Damage a second: 44 to infantry, 33 to light vehicles, 22 to tanks, 33 to ships, 27 to aircraft.
  - Strong against: Soldiers, vehicles.
  - Weak against: Lasers, jammers, large groups.
- **Falconer.** Attacks with a robot falcon, from 74 m away. She also takes over enemy drones near her.
  - Robot falcon: 150 he every 5 s, 74 m. Damage a second: 30 to infantry, 22 to light vehicles, 15 to tanks, 22 to ships, 18 to aircraft.
  - Strong against: Soldiers, vehicles, drones.
  - Weak against: Soldiers with rifles, tanks.
  - Sea: Can swim, but slowly and without shooting.
- **Mirror Tank.** Sends most of every beam and lightning aimed at it back to the enemy who shot.
  - Mirror lance: 122 ap every 2.6 s, 52 m. Damage a second: 12 to infantry, 47 to light vehicles, 47 to tanks, 47 to ships.
  - Strong against: Lasers, lightning, tanks.
  - Weak against: Missile soldiers, artillery.
  - Sea: Drowns on low ground when the sea comes.
- **Simurgh.** Great robot bird with 5 young ones. They fly out, attack by themselves and come back. New ones hatch when some fall.
  - Sharp feathers: 34 x 2 ap every 1.2 s, 44 m. Damage a second: 14 to infantry, 57 to light vehicles, 57 to tanks, 57 to ships, 57 to aircraft.
  - Strong against: Soldiers, vehicles, buildings.
  - Weak against: Anti-air, fighters, jammers.
- **Lenj.** Mother ship. She makes small rocket boats, up to 4, and they fight beside her.
  - Deck rockets: 62 x 4 he every 5 s, 66 m, 2.5 m blast. Damage a second: 50 to infantry, 37 to light vehicles, 25 to tanks, 37 to ships.
  - Strong against: Ships, vehicles, turrets.
  - Weak against: Submarines, bombers, Bristler.
  - Sea: Stops when the water is gone.
- **Lenj boat.** Small rocket boat from a Lenj. It stays near her and shoots at what comes close.
  - Boat rockets: 44 ap every 2.2 s, 42 m, 1.2 m blast. Damage a second: 5 to infantry, 20 to light vehicles, 20 to tanks, 20 to ships.
  - Strong against: Ships, tanks.
  - Weak against: Coxswain, soldiers, drones.
  - Sea: Stops when the water is gone.
