# Tidebreak Wars — Game Object Reference

> What the game has today is in [armies.md](armies.md), written from its own tables. This page is the older, larger plan: its rules for combat, tide and orders still hold, and its units come into the game one by one, some with new names and other numbers. Where the two differ, armies.md is right.

Nov 27, 2026

## How to use this reference

Every game object has one stat block, filed under its faction and type, and every number follows the units and rules below. Search an object's name or its file id (for example `halberd`) to jump to it.

| Unit | Meaning |
| --- | --- |
| m | Distance in metres. A Halberd tank is 10.2 m long. |
| m/s | Speed. 1 m/s = 3.6 km/h. |
| s | Time in seconds, at normal game speed. |
| BF | Brine-fire, the only currency. Costs are in BF. |
| HP | Hit points. Damage is counted in HP. |
| DPS | Damage per second against the target class the weapon is best at, with every shot hitting. |
| Power | Power produced (+) or used (−) by a building. |

| Stat block field | What it tells you |
| --- | --- |
| Cost · Build | BF price, and seconds to build at full power from the named building. |
| Requires | Buildings that must stand before it can be built. |
| Health · Armour | Hit points, and the armour class that sets how much each damage type hurts it. |
| Shield | Concord only: a barrier that soaks damage before health and recharges. |
| Speed · Turn | Top speed in m/s, and turn rate in degrees per second. |
| Moves | How it moves and where it can go at Ebb and at Flood. |
| Sight | Vision radius in m, and any hidden units it can reveal. |
| Weapon | Damage type, damage per hit, reload, range, splash radius, hit chance and valid targets. Weapon systems gives each weapon's full spec: delivery and projectile speed, blast falloff, friendly and self damage, aim, what it can detect and hit, and its firing AI. |
| Reliability | Hit chance against moving targets, plus any jam, overheat or breakdown rule. |
| Abilities | Active powers with their cooldowns. |
| Crush | What it can drive over, and what can drive over it. |
| On death | Wreck, salvage value and any explosion. |
| Model | The asset folder in the game-ready pack. |
| AI | Default stance and target priority, how it fights and moves, when it uses its ability by itself, and how it works with allies and its own buildings. The shared rules are under Unit AI and control. |

The same numbers ship as data in the asset pack: `data/objects.json` holds every object and rule; `data/units.csv`, `data/structures.csv`, `data/weapons.csv` and `data/special_weapons.csv` are the same tables for spreadsheets; `data/ai.json` holds every AI range, weight and timing; and `data/balance.csv` holds the balance sheet. This doc is currently ahead of the asset pack: where they disagree, this doc wins until the pack’s data files are regenerated. After that, the data files win.

## Combat rules

Damage is counted per hit: the weapon’s damage, scaled by its type against the target’s armour class, then by any bonuses. Health only falls when a hit gets past shields. There are five damage types and five armour classes, and no counter is ever absolute.

```latex
\text{damage taken} = \text{weapon damage} \times \text{type vs armour} \times \text{structure modifier} \times \text{veterancy} \times \text{bonuses} \times (1 - \text{cover}) \times \text{splash falloff}
```

| Damage type | Infantry | Light | Heavy | Hull | Air | vs structures | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Bullet | 100% | 60% | 25% | 25% | 100% | 25% | Rifles, machine guns, autocannon and flak rounds. |
| AP | 25% | 100% | 100% | 100% | 100% | 75% | Armour-piercing: tank shells, torpedoes, harpoons, naval mines and anti-air missiles. |
| HE | 100% | 75% | 50% | 75% | 60% | 150% | High explosive: artillery, rockets, bombs and grenades. |
| Fire | 150% | 75% | 35% | 40% | 25% | 125% | Flamers, furnace bombs and burning ground. Ignores cover. |
| Energy | 75% | 100% | 125% | 100% | 75% | 100% | Concord lances and prisms, Meridian lightning. Strongest against heavy armour. |

Read across a row: a 100-damage AP shell deals 100 to a Heavy tank, 25 to infantry, and 75 to a Heavy structure (100% x 75%). Structures keep their armour class and also apply the structure modifier column.

- **Shields** (Concord only) take damage first and recharge after 4 s without damage. Superweapon damage ignores shields unless an Aegis is overcharged.
- **Splash** deals full damage within 30% of its radius, falling to 25% at the edge. Splash hurts your own units at 25%; superweapons hurt everyone at 100%.
- **Hit chance** applies to each shot fired at a moving target. Stationary targets are always hit, except by scattering artillery. A missed shell still lands and still splashes.
- **Cover**: infantry in light cover take 25% less damage; in heavy cover or dug in, 50% less from Bullet, AP and HE. Fire ignores cover.
- **Minimum**: every hit deals at least 1 damage.
- **Squads**: health is per soldier, and a squad's weapon line is the fire of the whole squad. Its damage falls in proportion as soldiers die, and the squad is gone with its last soldier.
- **Health states**: below 50% a unit moves 10% slower; below 25% it moves 20% slower, fires 20% slower and smokes. A structure below 25% produces at half speed.
- **Repair**: vehicles and ships within 28 m of a building that makes them repair at 2% of max health per second, free, after 5 s without a hit. Structures repair at 2% per second for half their cost per full repair.
- **Wrecks**: a destroyed vehicle leaves salvage worth 15% of its cost. A sunken ship becomes salvage on the seabed, reachable at the next Ebb. Sold structures refund 50%.

**Veterancy** comes from the value of enemy health you destroy, measured against your own cost.

| Rank | Reached at | Bonus |
| --- | --- | --- |
| Rookie | Start | Base stats. |
| Veteran | 1x its own cost | +15% damage, +10% max health. |
| Elite | 2x its own cost | +30% damage, +20% max health, +10% fire rate, +5% accuracy. |
| Heroic | 4x its own cost | +50% damage, +30% max health, +20% fire rate, +10% accuracy, self-repairs 1% of max health per second after 5 s out of combat. |

## Weapon systems

Every weapon in the game uses the same fields, so one data table drives them all (`data/weapons.csv`). Damage types and armour are under Combat rules; this section covers how each weapon is delivered, what its blast does, what it can see and hit, and how it decides to fire. Firepower is damage per second before armour and hit chance.

**Delivery types**

| Delivery | Used by | Speed | Flight | Hit | Can be shot down by |
| --- | --- | --- | --- | --- | --- |
| Hitscan | Rifles, machine guns, the Skimmer nose gun, Leviathan anti-air | Instant | Straight line; needs line of sight | Hit roll | — |
| Lance bolt | Skiff Lancer, Halberd, Sentinel Turret | 300 to 400 m/s | Straight, no drop; needs line of sight | Hit roll | — |
| Shell | Tank, ship and defence guns | 400 to 600 m/s | Flat to 60 m, then a shallow arc; needs line of sight | Hit roll; misses land 2 to 4 m off | Recall Drones |
| Heavy shell | Anvil and Leviathan main guns | 280 to 300 m/s | High arc over walls and ships; an ally must see the target | Hit roll; misses land up to 4 m off | Recall Drones |
| Rocket | Thunderhead | 120 m/s | High arc; scatters up to 6 m | 60% land within 2 m | Aegis point-defence, Recall Drones |
| Guided missile | Kestrel, Skyguard Battery, Coral Battery | 240 to 280 m/s, turns 120 to 150°/s | Homes on its target; a lost lock goes wide; decoys can pull it | Hit roll | Aegis point-defence, Recall Drones |
| Bomb | Kestrel guided bombs, Zeppelin bomb bay | Glides at 60 m/s, or falls for 2.8 s from 38 m | Released over the target | Hit roll | — |
| Torpedo | Pike | 25 m/s, homes at 10°/s | Underwater; runs 65 m, then sinks | Hit roll | Recall Drones |
| Harpoon | Reefhand | 60 m/s | Slight drop | Hit roll | — |
| Flame stream | Stoker | 25 m/s | An 18 m sweeping arc; ignores cover | Always hits | — |
| Beam and arc | Prism drones, Lantern, Stormglass | Instant | A line to the target; arcs chain | Never misses | — |
| Flak shell | Flak Tower | 600 m/s | Proximity fuse: bursts within 3 m of an aircraft | Hit roll; a miss still bursts nearby | — |

**Blast radius.** A blast of damage D and radius R deals full damage inside 30% of the radius and falls in a straight line to 25% at the edge.

```latex
\text{blast damage}(d) = D \times \begin{cases} 1 & d \le 0.3R \\ 1 - 0.75\,\dfrac{d - 0.3R}{0.7R} & 0.3R < d \le R \\ 0 & d > R \end{cases}
```

- **Allies**: Allied units and structures inside a blast take 25%. Burning ground hurts allies at 25% too.
- **The shooter**: No weapon ever damages the unit that fired it.
- **Death blasts and strikes**: Explosions when something is destroyed, mass-destruction cards and superweapons hit everyone at 100%, allies and the owner included.
- **Structures**: Structures caught in a blast also take the structure modifier for the damage type (Combat rules).

**Detection and targeting**

- **What can be targeted**: A weapon fires only at what its team detects: visible or revealed units. Radar contacts and decoys can only be hit by force fire at the ground.
- **Line of sight**: A unit sees ground up to 3 m above its eyes, which are 2 m above the ground, or above the water it floats on. Higher ground is a wall: it hides what is on it and behind it. So a cliff looks down but not up, and at Flood ships and hovercraft see over it. Smoke and fog banks block sight entirely. Trees do not count in the first playable.
- **Aircraft**: Every unit sees aircraft inside its sight radius; cliffs and trees never hide them. Anti-air weapons can fire at any aircraft their team sees within range; weapons without air in their targets ignore aircraft. The Tier 2 building sounds an air-raid warning at 200 m.
- **Submerged units**: Hidden while submerged. Once revealed, a submarine can be hit by any weapon that targets ships, and a diver by any weapon that targets ground units.
- **Power**: A defence marked Needs power switches off while power use exceeds capacity. Unit weapons never need power.

### Concord weapons

| Weapon | On | Type | Damage | Cycle | Firepower | Delivery | Range | Blast | Friendly and self |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Service rifle** | Warden | Bullet | 14 | 0.6 s; the squad total, shared by its soldiers | 23.3/s | Hitscan, instant | 45 m | — | None: single target |
| **Twin lance guns** | Skiff Lancer | Energy | 32 x 2 | 1.2 s; both guns together | 53.3/s | Lance bolt, 300 m/s | 50 m | — | None: single target |
| **Lance cannon** | Halberd | Energy | 120 | 2.5 s | 48/s | Lance bolt, 400 m/s | 55 m (77 m locked down) | 1 m: full within 0.3 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **Gyre missiles (air mode)** | Kestrel | AP | 90 | 0.35 s; 8 a sortie, then rearms at an Airfield in 12 s | 257.1/s | Guided missile, 280 m/s, turns 120°/s | 70 m | — | None: single target |
| **Guided bombs (strike mode)** | Kestrel | HE | 450 | 1.5 s; 2 a sortie, then rearms | 300/s | Bomb (glides), 60 m/s from 35 m | 15 m (drop) | 6 m: full within 1.8 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **Twin 76 mm deck gun** | Lamplighter | AP | 70 x 2 | 2 s; both barrels together | 70/s | Shell, 450 m/s | 70 m | — | None: single target |
| **Pulse point-defence** | Aegis Walker | Energy | 25 | 0.5 s | 50/s | Energy pulse, instant | 45 m | — | None: single target |
| **Prism drones (16)** | Prism Carrier | Energy | 9 | 0.5 s; 16 drones of 60 HP; one is rebuilt every 3 s | 18/s per drone; 288/s for 16 | Beam from each drone, instant | 25 m from each drone, leash 120 m | — | None: single target |
| **Twin lance** | Sentinel Turret | Energy | 90 x 2 | 2 s; both lances together | 90/s | Lance bolt, 400 m/s | 70 m | — | None: single target |
| **Skyguard missiles** | Skyguard Battery | AP | 70 x 8 | 6 s; 8 cells over 2 s, then reloads | 93.3/s | Guided missile, 280 m/s, turns 150°/s | 95 m | — | None: single target |

| Weapon | Hits | Aim | On the move or power | Can be shot down | Firing AI |
| --- | --- | --- | --- | --- | --- |
| **Service rifle** | Ground | Soldier turns 360°/s; 0.3 s to aim | No: infantry stop to fire | No | Each soldier fires at the squad's target; spare soldiers move to a second target when the first will die. |
| **Twin lance guns** | Ground, ships | Fixed forward, 30° each side; the hull turns 140°/s | Yes, full hit chance | No | Fires during circling passes; Heavy first, then Light, then ships. |
| **Lance cannon** | Ground, ships | Turret 90°/s; fires within 3° | Yes, full hit chance (stabilised) | No | Leads moving targets. Under Lock Down it engages out to 77 m with 10 points more hit chance. |
| **Gyre missiles (air mode)** | Aircraft | Nose cone 30°; locks in 0.5 s | Fires on attack runs | Aegis point-defence, Recall Drones | Fires until the target dies, then switches; breaks away when empty. |
| **Guided bombs (strike mode)** | Ground, ships | Released within 15 m of the target, along its path | Drops on attack runs | No | Drops both bombs on one pass unless the first kills the target. |
| **Twin 76 mm deck gun** | Ground, ships | Turret 70°/s; fires within 3° | Yes, full hit chance | Recall Drones | Ships first, then Heavy; leads moving targets. |
| **Pulse point-defence** | Aircraft, missiles and rockets | Dome, all round; no turning | Yes | — | Missiles and rockets first, the one nearest to impact first, then aircraft. |
| **Prism drones (16)** | Ground, ships, aircraft | Each drone flies to within 25 m of its own target | Yes | No; the drones themselves can be shot down | Drones split over up to 4 targets, Heavy first, and orbit the carrier during Recall Drones. |
| **Twin lance** | Ground, ships | Turret 120°/s; fires within 3° | Static. Needs 10 power | No | Heavy first, then ships, then Light. Blinded for 6 s by a Flare. |
| **Skyguard missiles** | Aircraft | Launcher 180°/s | Static. Needs 10 power | Aegis point-defence, Recall Drones | Two missiles for each aircraft under 600 HP, the rest at the largest. |

### Ironward weapons

| Weapon | On | Type | Damage | Cycle | Firepower | Delivery | Range | Blast | Friendly and self |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Bolt rifle** | Conscript Line | Bullet | 9 | 0.9 s; the squad total, shared by its soldiers | 10/s | Hitscan, instant | 40 m | — | None: single target |
| **Furnace flamer** | Stoker | Fire | 18 | 0.25 s; overheats after 6 s of fire and vents for 3 s | 72/s | Flame stream, 25 m/s | 18 m | 4 m: full within 1.2 m, 25% at the edge | Allies in the blast take 25%; never the shooter. Burning ground hurts allies at 25% |
| **Heavy machine gun** | Mule | Bullet | 10 | 0.2 s | 50/s | Hitscan, instant | 40 m | — | None: single target |
| **Twin 120 mm cannon** | Bulwark | AP | 100 x 2 | 3.2 s; barrels 0.2 s apart | 62.5/s | Shell, 500 m/s | 50 m | 1 m: full within 0.3 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **12-tube rocket rack** | Thunderhead | HE | 80 x 12 | 10 s; 12 rockets over 2 s, then reloads | 96/s | Rocket, 120 m/s, high arc | 40–160 m | 5 m: full within 1.5 m, 25% at the edge; rockets scatter up to 6 m | Allies in the blast take 25%; never the shooter |
| **Torpedoes** | Pike | AP | 220 | 4 s | 55/s | Torpedo, 25 m/s, homes at 10°/s | 65 m | — | None: single target |
| **Deck gun** | Pike | AP | 45 | 1.5 s | 30/s | Shell, 400 m/s | 60 m | — | None: single target |
| **Twin 203 mm turrets (3)** | Anvil | HE | 280 x 6 | 5 s; 3 turrets of 2 guns | 336/s | Heavy shell, 300 m/s, arcs over walls | 10–85 m | 4 m: full within 1.2 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **Furnace bomb bay** | Zeppelin Forge | HE | 250 x 4 | 6 s; 4 bombs a release | 166.7/s | Bomb (free fall), falls for 2.8 s from 38 m | 8 m below it | 8 m: full within 2.4 m, 25% at the edge | Allies in the blast take 25%; never the shooter. Burning ground hurts allies at 25% |
| **Corner machine guns (4)** | Command Bastion | Bullet | 12 x 2 | 0.3 s; 2 rounds a burst | 80/s | Hitscan, instant | 50 m | — | None: single target |
| **88 mm gun** | Pillbox | AP | 100 | 2.2 s | 45.5/s | Shell, 600 m/s | 60 m | 1 m: full within 0.3 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **Twin flak guns** | Flak Tower | Bullet | 28 x 2 | 0.4 s; overheats after 8 s of fire and pauses for 3 s | 140/s | Flak shell, 600 m/s, proximity fuse | 85 m | 3 m: full within 0.9 m, 25% at the edge | Allies in the blast take 25%; never the shooter |

| Weapon | Hits | Aim | On the move or power | Can be shot down | Firing AI |
| --- | --- | --- | --- | --- | --- |
| **Bolt rifle** | Ground | Soldier turns 360°/s; 0.4 s to aim | No: infantry stop to fire | No | Each soldier fires at the squad's target. Dug in, it fires 30% slower. |
| **Furnace flamer** | Ground | Soldier turns 360°/s; sweeps 15° each side across groups | No: infantry stop to fire | No | Holds fire while an ally is within 4 m of the aim point. Vents when no target is left rather than mid-fight. |
| **Heavy machine gun** | Ground, aircraft | Turret 120°/s; fires within 10° | Yes, 15 points less hit chance | No | Infantry first, then aircraft, then Light vehicles. |
| **Twin 120 mm cannon** | Ground, ships | Turret 60°/s; fires within 3° | Yes, 15 points less hit chance | Recall Drones | Heavy first. If the first barrel kills, the second retargets. |
| **12-tube rocket rack** | Ground, ships, structures | Rack turns 40°/s and elevates 15 to 60° | Only when deployed (1.5 s) | Aegis point-defence, Recall Drones | Aims at the point with the most enemy value within 5 m. Holds fire if allies are within 10 m of it. |
| **Torpedoes** | Ships | Bow tubes, 20° each side; the hull turns 45°/s | Only while submerged | Recall Drones | Fires at ships within 45 m of its ambush spot, then moves 30 m away submerged while it reloads. |
| **Deck gun** | Ground, ships | Deck mount 60°/s | Only while surfaced | Recall Drones | Nearest target first, ashore or afloat. |
| **Twin 203 mm turrets (3)** | Ground, ships, structures | Turrets 30°/s; the rear turret covers 220° behind | Yes, 15 points less hit chance; double fire rate on Stabilisers | Recall Drones | Each turret picks its own target: groups and structures first, then Heavy. |
| **Furnace bomb bay** | Ground, ships, structures | Bay under the hull; releases when a target is within 4 m of the drop point | Drops while flying | No | Bombs whatever passes under it: groups and structures first. |
| **Corner machine guns (4)** | Ground | Four corner towers, 270° each | Static. No power needed | No | Each tower picks its own target, infantry first. |
| **88 mm gun** | Ground, ships | Dome turns 45°/s | Static. No power needed | Recall Drones | Heavy first, then Light, then ships. Garrisoned infantry pick their own targets. |
| **Twin flak guns** | Aircraft | Turret 90°/s | Static. Needs 10 power | No | Leads aircraft. Every burst hurts all aircraft within 3 m. |

### Meridian weapons

| Weapon | On | Type | Damage | Cycle | Firepower | Delivery | Range | Blast | Friendly and self |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Spear gun** | Reefhand | AP | 30 | 1.4 s; the squad total, shared by its soldiers | 21.4/s | Harpoon, 60 m/s | 35 m | — | None: single target |
| **Nose gun** | Skimmer | Bullet | 6 | 0.15 s; 2 s bursts | 40/s | Hitscan, instant | 40 m | — | None: single target |
| **Twin 57 mm guns** | Mantis | AP | 55 x 2 | 1.8 s; both barrels together | 61.1/s | Shell, 450 m/s | 50 m | — | None: single target |
| **Static pulse** | Lantern | Energy | 40 | 1 s | 40/s | Lightning arc, instant | 35 m | — | None: single target |
| **40 mm deck gun** | Tidecaller | AP | 35 | 1 s | 35/s | Shell, 400 m/s | 55 m | — | None: single target |
| **Triple 305 mm turrets (3)** | Leviathan | HE | 300 x 9 | 6 s; 3 turrets of 3 guns, each turret firing together | 450/s | Heavy shell, 280 m/s, arcs over walls and ships | 15–110 m | 4 m: full within 1.2 m, 25% at the edge | Allies in the blast take 25%; never the shooter |
| **Anti-air mounts (4)** | Leviathan | Bullet | 10 x 2 | 0.3 s; 2 rounds a burst | 66.7/s | Hitscan, instant | 60 m | — | None: single target |
| **Lightning arc** | Stormglass | Energy | 200 | 2.5 s | 80/s | Lightning arc, instant | 60 m | Chains to 2 more targets within 15 m, for 70% and 49% | Never chains to allies; never the shooter |
| **Harbour gun** | Lighthouse Battery | AP | 95 | 2 s | 47.5/s | Shell, 450 m/s | 75 m | — | None: single target |
| **Coral missiles** | Coral Battery | AP | 60 x 6 | 5 s; 6 tubes over 1.5 s, then reloads | 72/s | Guided missile, 240 m/s, turns 140°/s | 90 m | — | None: single target |

| Weapon | Hits | Aim | On the move or power | Can be shot down | Firing AI |
| --- | --- | --- | --- | --- | --- |
| **Spear gun** | Ground, ships | Soldier turns 360°/s; 0.3 s to aim | No: infantry stop to fire | No | Vehicles and ships first. Surfaces (1 s) before it fires. |
| **Nose gun** | Ground, ships | Fixed forward, 10° each side | Fires on strafing passes | No | Strafes infantry and Light vehicles, then loops back for another pass. |
| **Twin 57 mm guns** | Ground, ships | Turret 90°/s; fires within 3° | Yes, 15 points less hit chance | Recall Drones | Tank form: Heavy first. Boat form: ships first. |
| **Static pulse** | Aircraft | All round | Yes | No | Pulses at the nearest aircraft within 35 m. The jamming field works whether or not it fires. |
| **40 mm deck gun** | Ground, ships | Turret 90°/s; fires within 3° | Yes, 15 points less hit chance | Recall Drones | Ships first, then targets ashore. |
| **Triple 305 mm turrets (3)** | Ground, ships, structures | Turrets 25°/s; turret 3 covers the rear | Yes, 15 points less hit chance | Recall Drones | Turrets split their targets: structures and groups first. Full broadsides at targets over 2,000 HP. |
| **Anti-air mounts (4)** | Aircraft | Four mounts, two a side, 180° each | Yes, full hit chance | No | Each side's pair picks its own aircraft. |
| **Lightning arc** | Ground, ships, aircraft | Orb, all round | Yes, except on the seabed of deep water | No | Picks the target with the most other enemies within 15 m. Never chains to allies. |
| **Harbour gun** | Ground, ships | Turret 60°/s; fires within 3° | Static (the barge can sail). Needs 10 power | Recall Drones | Ships first, then Heavy, then Light. |
| **Coral missiles** | Aircraft | Launcher 180°/s | Static. Needs 10 power | Aegis point-defence, Recall Drones | Splits the salvo over two aircraft when both are under 300 HP. |

### Special weapons: abilities, death blasts, strikes and superweapons

Damage that comes from an ability, a destroyed object, a doctrine card or a superweapon rather than a unit's gun. Death blasts and mass-destruction strikes hit everyone at 100%.

| Weapon | Source | Type | Damage | Radius | Delivery and timing | Friendly and self | AI |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Ram | Bulwark ability | AP | 300 to the first Heavy target; crushes light vehicles and walls | Contact | 4 s charge at +80% speed; cooldown 25 s | Steers around allies | Autocast off; see the Bulwark. |
| Creeping Barrage | Thunderhead ability | HE | 24 x 80 | 5 m each, along a 40 m line | Over 8 s; cooldown 45 s | Allies 25% | The player draws the line; with autocast on it follows the longest line of defences in range. |
| Drifting Mines | Tidecaller ability | AP | 350 to the first enemy ship | Contact | 6 mines; arm in 3 s, last 3 minutes, drift with the tide; cooldown 40 s | Never trigger on allies | Autocast on; see the Tidecaller. |
| Limpet charge | Pearl Diver (Coral Sultanate) | AP | 300 | Contact | Planted on a ship or water structure; detonates after 5 s; restocks at a Dojo Barge | None | Plants on the largest ship within 10 m. |
| Crush | Tracked and legged crushers | — | Kills a crushable unit outright | The crusher's footprint | On contact | Never crushes its own team | On Aggressive, crushers path through enemy infantry. |
| Burning ground | Stoker flamer, Zeppelin bombs, Halo Array | Fire | 10, 20 and 20 per second | The burnt patch | 6, 8 and 8 s | Allies 25% | Units on Guard step out of it. |
| Stoker tank burst | Stoker death, 25% chance | Fire | 60 | 4 m | Instant | Everyone 100% | — |
| Rack cook-off | Thunderhead death | HE | 120 | 6 m | Instant | Everyone 100% | — |
| Orb burst | Stormglass death | Energy | 300 | 12 m | Instant | Everyone 100% | — |
| Airship crash | Zeppelin Forge death | HE | 800 | 15 m | Falls for 6 s, then explodes | Everyone 100% | A warning marker appears under it; units on Guard move out. |
| Fusion Plant blast | Fusion Plant destroyed | HE | 300 | 12 m | Instant | Everyone 100% | — |
| Furnace burst | Furnace Plant destroyed | Fire | 200 | 10 m | Instant | Everyone 100% | — |
| Fuel drums | Neutral prop | HE | 250, plus burning ground for 6 s | 8 m | When destroyed | Everyone 100% | Units never take cover next to them. |
| Artillery Barrage | Ironward doctrine, Tier 2 | HE | 20 x 200 | 5 m each, in a 40 m circle | Over 10 s | Allies 25% | Player-aimed. |
| Prism Lance | Concord mass destruction | Energy | 3 x 1,500 | 12 m each, in a 50 m area | 5 s warning | Everyone 100% | Player-aimed. Units step out of the warning area. |
| Iron Rain | Ironward mass destruction | HE | 30 x 300 | 6 m each, along a 150 m line | 6 s warning | Everyone 100% | Player-aimed. Units step out of the warning area. |
| Typhoon | Meridian mass destruction | Energy | 80 per second | A 40 m storm that crosses 200 m in 20 s | 6 s warning; grounds aircraft and pushes ships | Everyone 100% | Player-aimed. Units step out of its path. |
| Halo Array | Concord superweapon | Energy | 600 per second in the core, 150 at the edge | A 9 m wide beam, steered at up to 8 m/s | 5 s preview; burns for 10 s | Everyone 100% | A command structure keeps at least 30% health. |
| Quake Hammer | Ironward superweapon | HE | 3,000 to structures; 1,200 to 300 to units | 40 m | 10 s warning while it tunnels | Everyone 100% | A command structure keeps at least 30% health. |
| Maelstrom Engine | Meridian superweapon | Energy | 400 per second in the 12 m eye; ships that stay 3 s sink | 45 m whirlpool pulling at 4 m/s | 5 s warning; lasts 15 s | Everyone 100% | Only on water or flooded tiles. |

## Movement, terrain and the tide

The tide runs a 8:00 cycle that every player can see, and it decides where each locomotion type can go. Armour pushes at Ebb, fleets at Flood, and amphibious units own the transitions.

| Phase | Length | Seabed flats | Lowland | What changes |
| --- | --- | --- | --- | --- |
| Ebb | 150 s | Dry land | Dry land | Salvage fields exposed. Ships left in the flats are beached: they fire but cannot move. |
| Rising | 90 s | Wading, then shallow | Dry, wading in the last 15 s | Siren 10 s before. Ground units slow by 30% in wading depth. |
| Flood | 150 s | Shallow (deep in channels) | Shallow water | Ships reach inland targets. Lowland structures without stilts go offline. |
| Falling | 90 s | Shallow, then wading | Drains first | Stranded ships get a 10 s refloat warning before they beach. |

High ground never floods. Tide Stations let their holder move the next phase by 20 s, once per cycle. Ranked maps use this standard cycle; map makers can change it.

| Water depth | Depth | Rule |
| --- | --- | --- |
| Dry | 0 m | Normal ground. |
| Wading | up to 1.2 m | Ground units move 30% slower. Ships cannot enter. Hover, amphibious and legged units are unaffected. |
| Shallow | 1.2 to 3 m | Ships and amphibious units move freely. Submarines must surface. Ground units are swamped. |
| Deep | over 3 m | Ships, submarines (submerged) and divers. Amphibious walkers cross on the seabed at half speed and cannot fire. |

**Swamped.** A non-amphibious ground unit caught in shallow or deep water cannot fire, moves at 25% speed towards the nearest dry or wading tile and loses 3% of its max health per second. Infantry swim instead: 50% speed, no firing, no damage.

| Terrain | Foot | Wheeled | Tracked | Hover | Legged |
| --- | --- | --- | --- | --- | --- |
| Road, deck, concrete | 100% | 100% | 100% | 100% | 100% |
| Grass, packed earth | 100% | 90% | 95% | 100% | 100% |
| Dry sand flats | 90% | 70% | 90% | 100% | 85% |
| Wet sand, mud | 80% | 60% | 85% | 100% | 80% |
| Rock, rubble, craters | 70% | 50% | 70% | 85% | 90% |
| Cliff face (over 35 degrees) | — | — | — | — | 50% |
| Wading water | 70% | 70% | 70% | 100% | 100% |
| Shallow water | 50% | 25% | 25% | 100% | 60% |

Locomotion types not in the table: **Naval** ships need water deeper than their draft; **Submarines** need over 3 m to dive; **Rotor**, **Jet** and **Airship** aircraft ignore terrain and the tide. Amphibious wheeled units (Tanker, Mule, Mantis) float at their water speed instead of being swamped.

**Tide affinity** (each faction’s best phase): Concord +8% damage during Rising and Falling; Ironward +10% damage during Ebb; Meridian +10% damage during Flood. Concord gets less per second because its windows are longer (180 s against 150 s).

## Unit AI and control

Units are not scripted. Each one compares what it could do now and takes what is worth most, so the same unit acts differently when the odds, its health, its friends or the tide change. The player's order always wins; the AI fills the time between orders. The simulation runs at 20 ticks a second. Each unit near an enemy thinks twice a second, staggered across units, and looks for a better target every 0.4 s.

Units are equally clever on both sides and at every difficulty level.

**Behaviour layers**, highest first

1. **Player order**: Move, attack, force fire, ability or stop. Always wins, and clears any AI plan that conflicts with it.
2. **Survival**: Swamped, stranded or swimming units head for safe ground; units step out of burning ground and out of a superweapon or strike warning area unless they are on Hold Position.
3. **Judgement**: Within its stance, stand at the place and shoot at the target that are worth most (below).
4. **Autocast**: Abilities with autocast on are used when they are worth more than anything else the unit could do.
5. **Idle**: Keep spacing and give way to traffic. Infantry take cover.

**Stances**

| Stance | Engages | Chases | Returns | Default for |
| --- | --- | --- | --- | --- |
| Aggressive | Anything it sees | Up to 60 m past its order point | After 5 s with nothing in sight | Strike aircraft |
| Guard | Anything within weapon range + 20 m, and anything attacking an ally within 30 m | Up to 30 m | To its guard point after 3 s without a target | All other units |
| Hold Position | Only what comes into weapon range | Never moves; turns in place | Does not move | Deployed and locked-down units |
| Hold Fire | Nothing unless ordered; hidden units with ambush on still strike | Never | Does not move | Haulers, builders, transports and the Pike |

**Orders and controls**

| Order | Standard key | What the unit does |
| --- | --- | --- |
| Move | Right-click ground | Paths to the point and ignores enemies on the way. Weapons that fire on the move still fire. |
| Attack-move | A, then click | Moves and engages whatever it meets under its stance, then carries on to the point. |
| Attack | Right-click an enemy | Pursues that target. When it is lost from sight, the unit goes to where it was last seen, and gives up there. Ignores others unless it cannot reach the target. |
| Force fire | Ctrl + click | Fires at a unit, an ally or the ground. Splash weapons shell the spot. The only way to fire at a radar contact. Goes on until told otherwise, or for 10 s when more orders wait. |
| Force move | G, then click | Moves even if an enemy is under the mouse. |
| Reverse | Hold D and click, one place after the other, or D and then click | Vehicles and ships back up at 50% speed with their guns kept on the target. |
| Patrol | M, then click | Goes there and back for ever and fights on the way. Shift adds points, and a click on the first one closes the way into a circle. Points that the sea closes are left out. With other orders behind it, it goes round once. |
| Escort | / and click a friend, or right-click a friend | Stays with a unit or a building, at its speed, and fights what comes near. Ends when the friend is lost. |
| Stop | S | Cancels all orders and keeps the stance. |
| Scatter | X | The group spreads out 10 m from its centre. Soldiers in a house and everybody in a transport come out. |
| Go inside | Right click on a house | Soldiers go in, or storm it when enemies hold it. |
| Ability | F | Uses the unit ability. In a queue it waits its turn; what comes behind a Lock Down waits until the player lets the tank go. |
| Ability by itself | Ctrl + F | Units use their ability when they see fit, or stop doing so. |
| Automatic repairs | Ctrl + C | Badly hurt units (below 45%) drive to the nearest building that repairs them, and come back to their post when they are whole. Off at first. |
| Stance | Alt + A, S, D, F | Aggressive, Guard, Hold Ground, Hold Fire. |
| Formation move | Both buttons and drag | The group forms a line between the two places and moves at the slowest member's speed. |
| Retreat | B | Units go home, side by side with those of their type. Who stands where the sea comes or goes first saves itself, and a second press sends it home: land units go to the nearest cell that stays dry through the next Flood. Ships go to the nearest water that stays deep enough through the next Ebb. |
| Powers | Alt + O. Held, with 1 to 9 | Opens or closes the column of powers. A number chooses one from the top. |
| Lay mines | Alt + M, then a drag, Ctrl and a drag, or a click | A line, an area or a small patch. Engineers lay them on land, armed ships at sea. High water washes the ones on low ground away. See [rules.md](rules.md#mines). |
| Wait for the sea | Shift + V | A step in a queue: land units wait until the Ebb begins, ships until the Flood. They wait on safe ground if the sea would catch them. |
| Tide preview | Hold V | Hatches the ground that floods or dries next. Gives no order. |
| Queue | Shift (or Alt) + any order. With Alt a left-click is enough | Adds the order after the current ones. |
| Plan | Ctrl + Z | Orders pile up and start together when the key is pressed again. |
| Rally point (with buildings) | Right-click with a production building selected | New units drive there when they leave the building. |

The keys are those of Red Alert 3 with two that the owner wished for (T the same type, W the soldiers). Keys, mouse, trackpad and controller can be changed in Settings, Controls: see [controls.md](controls.md). The list there is `game/Keys.cs`.

**Choosing a target.** Each weapon scores every enemy it is allowed to hit and fires at the highest score.

```latex
S = \frac{V \times P \times (1 + T) \times K \times O}{1 + d / R}
```

| Term | Meaning |
| --- | --- |
| V | Value destroyed each second: the target's price, times the hit chance, divided by the time it takes to kill it from its present health. A nearly dead tank is worth eight times a fresh one. |
| P | Priority weight from the unit's target list: 1.5 for the first class named, 1.2 for the second, 1.0 for the rest. |
| T | Threat: +0.5 if the target can hit this unit from where it is, +0.5 more if it is shooting at this unit or an ally within 30 m. |
| K | Stickiness: 1.25 for the current target, so units do not flick between targets. |
| O | Overkill: 0.3 if shots from allies are about to kill it, otherwise 1. |
| d / R | Distance to the target over this weapon's range. |

**Choosing a place.** A unit on Guard or Aggressive, or on an attack-move, scores the place where it stands and up to 16 places 10 m and 22 m around it. It goes to the best one if that is clearly better, and while it has a target in reach it must be a little better still: who changes his place all the time does not shoot.

```latex
W = G - C \times L + Z
```

| Term | Meaning |
| --- | --- |
| G | Gain: the best V it could have from there. A target up to 40 m out of range still counts a little, so units close in. |
| L | Loss: for every enemy that could hit it there, the unit's own price over the time that enemy needs to kill it, times the chance that the enemy picks this unit out of all it can reach. It does not count on friends to draw the fire. |
| C | Caution, 0.2 to 2: higher against bad odds within 80 m and for a shaken unit, 35% lower on Aggressive. |
| Z | Pull towards the goal of the attack-move, which grows the longer the attack hangs back, or towards the guard point. |

- **The sea**: Places that are closed, or from which it could not get back in time, are never chosen. So a chase stops at the edge of the rising water.
- **What comes out of it**: Ships stay where only they can fire. Hurt units step back behind healthy ones. Light units avoid a tank alone and attack it together. Several units spread their fire instead of wasting it on one dying enemy.
- **No endless staring**: An attack-move that has had no target and taken no hit for 8 s goes on, whatever it costs. A unit on guard ignores targets it could never reach from its post.
- **Nerve**: Every unit has a nerve from 0 to 1000, about 500 at rest and a little different for each. A friend lost within 40 m costs 90 and an enemy destroyed adds 60; hits cost a little too. It recovers in about 10 s for each 90 points. Nerve only changes caution: a shaken unit still obeys every order.
- **Ties**: Equal scores go to the first one found, in an order that favours neither side.
- **Calls for help**: An enemy that shoots at an ally within 30 m counts as near, even when it is out of the unit's own reach.
- **Help for buildings**: Idle units on Guard or Aggressive within 100 m (in missions 60 m) of a building of their side that is shot at go to where they can hit the attacker, when that is within 60 m (Aggressive 110 m) of their post or of the walls, and when they are strong enough together. Then they go back, beside their post when somebody else stands there.
- **Fire from out of reach**: Who is hit and cannot shoot back goes there in the same way, or out of that reach when it is near. Nobody does it on Hold Position.
- **Going together**: A group on an attack-move goes as one: who is ahead slows down to the pace of the slowest, tanks stop beyond the goal and guns, engineers and helpers before it. The first who meet a stronger enemy wait up to 20 s for the others. A plain move waits for nobody.
- **Jams**: Friends who block each other for four seconds squeeze past.
- **Guns too close**: A gun with a least distance steps back until it can shoot.
- **Red areas**: Idle units of a person leave the target area of a weapon of mass destruction, and come back when the air is clean. Air defence stays as long as there is a missile to shoot down.
- **Focus fire**: An attack order from the player makes the whole selection fire at one target.
- **Garrisons**: Infantry inside a building pick their own targets from the building's position, using the building's sight.

**Aiming and pinpointing**

- **Turning and firing cone**: A weapon fires only once its turret, or the whole unit for fixed guns, points within the cone: 3° for shells and lance bolts, 10° for hitscan guns, 30° for guided missiles. Bombs release when the target is within 4 m of the drop point.
- **Leading**: Weapons with travel time aim where the target will be at impact, from its current velocity.
- **The hit roll decides**: Each shot rolls its hit chance when it is fired. A hit flies to the predicted point; a miss flies to a scatter point 2 to 4 m away, or within the weapon's scatter for artillery. Physics never decides a hit, so replays and multiplayer stay in step.
- **Hit chance**: The table value is the chance against a moving target; a still target is always hit, except by scattering artillery. Moving shooters lose 15 points unless the weapon is stabilised. Veterancy adds 5 or 10 points, Lock Down 10. Jamming multiplies the result by 0.6. The result is kept between 5% and 100%.
- **Line of fire**: Direct-fire weapons do not shoot through allies, structures, cliffs or high ground. A blocked unit side-steps up to 10 m to clear the line; on Hold Position it waits.
- **Arcing weapons**: Rockets and heavy shells arc over walls, ships and cover. They need any allied unit to see the target, so they can fire past their own sight.
- **Minimum range**: Weapons with a minimum range back off to it when the unit is free to move; otherwise they hold fire.

### Movement and pathfinding

- **Navigation grid**: 2 m cells built from the 48 m terrain tiles, with a cost layer for each locomotion: foot, wheeled, tracked, hover, legged, naval (one layer for each draft: 0.9, 1.0, 1.1, 1.6, 2.0 and 2.6 m) and submarine. Aircraft steer freely and use no grid.
- **Planner**: Hierarchical: A\* over the 48 m tile graph, then a flow field inside each tile that a group shares. Units re-plan every 2 s and when blocked.
- **Tide-aware costs**: The tide clock is fixed, so the planner looks up the water depth each cell will have when the unit gets there. A cell that will be shallow or deeper on arrival is closed to non-amphibious ground units. Cells that will drain below a ship's draft within 15 s of arrival are closed to that ship. Every unit re-plans at each phase change and whenever a Tide Station, Sea Wall, Drain or Spring Surge moves the water.
- **Terrain cost**: Cost per cell is 1 divided by the speed factor in the terrain table. Units take a road if it is no more than 20% longer.
- **Formations**: Groups keep their offsets and move at the slowest member's speed. Infantry keep 1.5 m between soldiers, vehicles 6 m and ships one and a half hull widths, so one blast hits fewer of them.
- **Avoidance**: Units steer around each other by size: infantry give way to light vehicles, light to heavy and heavy to Tier 3. Idle units step aside for moving ones. No unit stops on a production exit, a build site or a bridge section.
- **Crushing**: On Aggressive, crushers path through enemy infantry, fences and walls on purpose. They never crush their own team: they slow to 30% and nudge through, and friendly infantry step aside.
- **Stuck**: After 3 s without progress a unit side-steps, then re-plans, then reports Cannot reach.
- **Tide evacuation**: Each idle non-amphibious ground unit leaves in time for its own trip: it goes when the water is closer than twice its travel time to safe ground plus 30 s. It reserves a free place there and never stops on a ramp. An order to ground that the unit could not leave again before the flood shows a warning. At the Falling refloat warning, idle ships in water that will drain below their draft move to deeper water. Units on Hold Position stay where the player put them.
- **Aircraft**: Each type flies in its own height band: Gull 12 m, Lantern 20 m, Skylift 25 m, Skimmer 30 m, Kestrel 35 m and Zeppelin Forge 38 m. Aircraft keep 6 m apart. Jets cannot hover, so they circle their guard point (60 m radius) when idle. Rotors hover, and the airship holds station.

### Stealth and detection

| State | What it means | Can be targeted |
| --- | --- | --- |
| Visible | Inside an enemy's sight and line of sight. | Yes |
| Hidden | A stealth unit meeting its condition. It is not drawn and cannot be targeted. | No |
| Revealed | A hidden unit inside a detector's range. It is drawn with a ripple and can be targeted. | Yes |
| Radar contact | A dot on the minimap with no sight of it, such as a shot fired from out of sight. | Only by force fire at the ground |
| Decoy | A false radar contact from a Lantern's Decoy Burst or the Ghost Fleet card. | Only by force fire at the ground |

| Hidden unit | Hidden while |
| --- | --- |
| Reefhand | Submerged and still. Inside coral it stays hidden while moving slowly (under 1 m/s). |
| Skimmer | On Listening Post: landed on water and still. |
| Pike | Submerged, in water over 3 m deep. |
| Any unit in a Fog Bank | Still, inside a Meridian Fog Bank. |

| Detector | What reveals hidden units |
| --- | --- |
| Sonar | Gull Sonar Buoy (40 m for 60 s), Skimmer Listening Post (40 m), Lighthouse Battery beacon (40 m). Reveals submerged and hidden units. |
| Sweeps and flares | Recon Sweep (60 m for 10 s) and the Gilded Lamplighter's Flare (10 s) reveal everything in the area. |
| Close contact | Any enemy unit within 8 m reveals a hidden unit. |
| Firing | A hidden unit that fires is revealed for 3 s to the team it hit. Any unit firing from outside its target's sight shows the place it fired from, 8 m around, for 3 s: whoever is there can be seen and targeted. |

- **Ambush**: Hidden units hold fire. With ambush on, the default, they wait until a target comes within 70% of their range, or until they are revealed, and then strike.
- **Shoot and move**: After firing, a hidden unit that can still move relocates 20 to 30 m before it hides again.
- **Avoiding detectors**: Hidden units add 100% to path costs within 40 m of a known buoy, post or beacon.
- **Smoke, fog and squalls**: Steam Smoke, Smoke Pots and Fog Banks block line of sight in and out. A Local Squall halves vision inside it.
- **Jamming**: Inside a Lantern's 35 m field, enemy hit chance is multiplied by 0.6 and those units stop feeding the minimap.
- **Decoys**: Units never pick a radar contact as a target by themselves. A guided missile aimed at a target within 20 m of a decoy has a 50% chance to chase the decoy instead.
- **Shared sight**: Whatever one unit or structure sees, its whole team sees. Allied players in team games share sight too.
- **Air-raid warning**: A Radar Uplink, Tech Works or Research Pagoda sounds an air-raid warning when enemy aircraft come within 200 m of your structures.

### Allies and your own buildings

- **Friendly fire**: Splash weapons hold fire while an ally stands inside the blast radius at the aim point, unless the player force-fires or the target is a structure. Even then they hold if 3 or more allies would be hit.
- **Support positions**: Support units place themselves at the centre of the group they guard: the Aegis Walker 10 m behind its centre, the Lantern over its centre. The Tinker stays 10 m behind the fighting.
- **Repairing**: Engineers on Guard repair damaged allied structures and vehicles within 20 m. Structures under attack come first, then units below 50% health.
- **Transports**: Passengers walk or swim to the transport and board in 1 s each. A transport unloads only when ordered, except that a Mule below 25% health unloads its passengers on the nearest dry cell.
- **Escorting**: A unit on Guard of another unit follows it at 8 m and engages anything that attacks it. Escorting ships keep to the seaward side.
- **Allied players**: In team games, allied players' units are allies: shared sight, 25% friendly fire, and no shared control unless the lobby allows it.
- **Leaving production**: New units leave by the building's exit point (the SOCKET\_exit sockets in the 3D models) and go to the rally point. If the rally point will be under water when a non-amphibious unit arrives, the unit waits at the exit and the rally flag flashes.
- **Repairs**: Vehicles and ships within 28 m of a building that makes them repair for free. With "Automatic repairs" on, a unit below 45% health that stands idle or is on an attack-move drives to the nearest one. The switch is beside the stances, and in Settings for all new units. It is off by default; a computer sends its hurt units home itself.
- **Garrisons**: Infantry garrison on order: Pillbox 2, Extractor Bunker 4, Tide Station 4, Lighthouse 6, Fishing hut 3. They leave by themselves when the building falls below 20% health. Fire damage on a garrisoned building also burns the occupants at 50%.
- **Base defence**: Idle units on Guard within 60 m of your structures answer attacks on those structures.
- **Construction**: Units keep clear of building footprints and Skylift drop zones. A builder whose site is under fire waits 40 m away until it is quiet, unless it was ordered to go anyway.
- **Haulers**: Haulers run a loop to the nearest extractor holding at least 250 BF, or a salvage field, and then to the nearest drop-off. Two haulers do not queue at one extractor: the second goes to the next. When attacked, a hauler runs to the nearest friendly defence or army group and goes back to work after 10 s without damage.
- **Docking**: Kestrels land on free Airfield pads and circle when all three are taken. Zeppelin Forges dock at their mast, and Lanterns land on a Gyro Pad.
- **Power**: Powered defences switch off when power use exceeds capacity, and a superweapon's charge pauses. Unit AI is never affected by power.

### Structure AI

| Structure | Scans | Targets first | Rules |
| --- | --- | --- | --- |
| Sentinel Turret | 70 m | Heavy, then ships, then Light | Needs 10 power. A Lamplighter Flare blinds it for 6 s. |
| Skyguard Battery | 95 m | Aircraft, largest first | Needs 10 power. Splits each salvo: 2 missiles for each aircraft under 600 HP, the rest at the largest. |
| Command Bastion | 50 m | Infantry, then Light | Each of its four corner towers picks its own target. |
| Pillbox | 60 m | Heavy, then Light, then ships | Needs no power. Garrisoned infantry pick their own targets. |
| Flak Tower | 85 m | Aircraft, nearest first | Needs 10 power. Leads its targets. Pauses for 3 s after 8 s of fire. |
| Lighthouse Battery | 75 m | Ships, then Heavy, then Light | Needs 10 power. Its beacon spots for every allied weapon and reveals submerged units within 40 m. |
| Coral Battery | 90 m | Aircraft, nearest first | Needs 10 power. Splits a salvo over two aircraft when both are under 300 HP. |
| Production buildings | — | — | Hold a build queue, a rally point and their exit points; repair the units they make within 28 m of their walls. |
| Superweapons | — | — | Fire only when ordered. The computer's targeting is under Difficulty levels. |

### Engine notes

- **Deterministic simulation**: a fixed 20 Hz step in fixed-point maths with lockstep multiplayer. Rendering interpolates between ticks at the display rate.
- **Randomness**: one seeded generator per match. Hit rolls and scatter are drawn when a shot is fired, so a replay re-runs exactly.
- **Budgets**: up to 600 units; 40 path requests a tick; idle units off screen think once a second.
- **Tuning**: the numbers of this section are in `World.Mind.cs`, `World.Combat.cs` and `Skill` in `Bot.cs`. The original pack's `ai.json` holds the first draft.

## Economy, power and production

Brine-fire is the only currency. A skirmish starts with 6,000 BF, a command structure and starting units (Concord: 1 Sentinel Turret, 1 Halberd and 2 Skiff Lancers; Ironward: 1 Foundry Crawler; Meridian: 2 Tinkers), and income comes from vents, salvage and wrecks. The command structure itself earns 150 BF per minute, so that nobody is ever stuck for good.

- **Vents**: hold one with any unit for 6 s, uncontested, to capture it. It counts towards Tier 3, its owner sees 24 m around it, and he may put an extractor on it from any distance. An extractor pumps 12 BF/s (720 per minute) straight to its owner. While it stands nobody can take the vent: an enemy has to destroy it.
- **Salvage fields**: 1,500 BF each. Any land or hover unit collects 25 BF/s by standing within 12 m, as long as the field is dry and no enemy stands there too. What is left waits for the next Ebb, and every Flood adds 1,000 BF.
- **Wrecks**: 15% of a destroyed unit’s cost. They burn for 5 s; then the first land or hover unit that touches one takes all of it. Under water a wreck waits for the Ebb, so a ship that sinks over the flats is money for tanks. After 5 minutes it is gone, and what sinks in deep water is lost.
- **Paying**: the price is taken bit by bit while a thing is made. Without money the work stops and goes on when some comes in. Cancelling gives back what was paid. A sold building pays half its price for the health it has left.
- **Queues**: every building works on one thing at a time. The command structure builds a defence and another building at the same time. A finished building waits until it is placed and holds up the next of its kind. A power plant that is ordered while power is short goes to the front: behind plants that are ordered already, before everything else, also before a finished building that waits for its place. What was begun waits and keeps its work and its money.
- **Power** is a capacity. When use exceeds capacity, production runs at half speed, defences switch off, and Concord shields stop recharging. Extractors and the minimap go on.
- **Repairs**: a building repairs 2% a second for half its price from nothing to whole, so repairing before a sale wins nothing. A factory repairs the units it makes within 28 m of its walls for nothing, 2% a second, once they have been left alone for 5 s.
- **Losing**: a player is out when nothing is left that makes buildings or units, and no base vehicle. In a team everything he still has goes to an ally.
- **What a job needs** is asked again when its turn comes: without a Radar Uplink the next Halberd waits, and the one that was begun is finished.
- **Supply**: what a unit counts for in the size of the army. There is no cap.

**Gold and oil** (maps for more than two, money not unlimited).

| | Gold field, small / large / very large | Gold Refinery / Gold Smelter | Gold Runner / Gold Crawler | Oil Refinery / Oil Works |
| --- | --- | --- | --- | --- |
| Price | | 1,500, with one truck | 600 / 750 | 1,300 |
| What it brings | Holds 9,000 / 24,000 / 45,000. 90 / 250 / 450 grow again in a minute | The gold of its trucks | 500 / 700 with each load, 25 a second while it loads | 420 a minute for the first one of a base, then 75, 55, 40 and 30% of that |
| How to hurt it | Stand in it with guns: no truck comes | Break it | Shoot at it: it drives home. Its wreck holds half of its gold | Break it: fire within 13 m for 9 seconds |

A gold refinery may stand up to 60 m outside the circle when that is beside gold. Beside gold a vent brings 75% of what it brings elsewhere.

**Where a building may stand.** The ground must be level, free and in sight, and inside the circle of 120 m around a base building of the player or of an ally, from middle to middle. An extractor may stand on any vent that he holds. A base vehicle from the factory unfolds into one more base building anywhere on land, in 10 seconds, and folds up again. Between two buildings stays a street of 6 m, ramps and vents stay clear, and a place is refused if it would shut anybody in.

| Ground | Without sea legs | With sea legs (+25% of the price, paid when it is placed) |
| --- | --- | --- |
| High ground | Always works | Not needed and not charged |
| Lowland and flats | Can be placed while the water is at most 1.2 m deep. Goes offline while it is deeper: no power, no work, no income, no shots. It takes no harm | Can be placed at any tide and always works, but takes a third more damage |
| Deep water | Only the Naval Yard | It floats and always works, and takes a third more damage. Not for a War Hangar: tanks could not drive out |

A tank that is finished while the sea stands around its factory stays inside until the Ebb. A Naval Yard needs deep water at every tide. Slopes, and places half in deep water, are never allowed. Meridian barges float and stay online.

| Faction | Builds by | How it works | Hauling | Power |
| --- | --- | --- | --- | --- |
| Concord | Prefab drop | Queue at the Harbour Command, then a Skylift lands it anywhere in radar range. Fragile (double damage) for 5 s while it settles. | Tanker, 500 cargo, fast and unarmed | Fusion Plant: +50 for 700 BF |
| Ironward | Crawling foundry | A Foundry Crawler drives to the site and assembles the structure in stages. Cheap and tough, never quick. | Hauler, 600 cargo, armoured | Furnace Plant: +60 for 600 BF |
| Meridian | Anchored flotilla | Built as a barge at the Harbour Palace, sails at 3 m/s to its spot and anchors in 10 s. Can lift anchor and move. | None: Extractor Barges stream 10 BF/s straight to the treasury | Tidal Generator: +30 to +70 for 650 BF |

| Tier | Unlocked by | Opens |
| --- | --- | --- |
| 1 | Command structure | Infantry, scouts, light vehicles, extractors, basic defences, first doctrine slot |
| 2 | Radar Uplink, Tech Works or Research Pagoda | Main battle units, navy, aircraft, second doctrine slot |
| 3 | Research Spire, or the 1,500 BF Tier 3 charter, plus two vents held | Heavy and experimental units, superweapon, tide tool, third doctrine slot |

**Doctrine cards** charge from combat and territory: 1 charge per 100 BF of enemy value destroyed, and 1 per held vent per minute. You pick 3 of your faction’s 9 cards before the match, and one slot opens per tier. The full pools are under Superweapons and weapons of mass destruction.

## Difficulty levels

The levels change how well the computer leads, not how clever its units are. Every level above Easy also gets more income and faster building, and Hard and Admiral tougher units, because the owner of the game won too easily, two against six, and wanted all levels harder. The menu says the first of these. The campaign also scales enemy damage, health and reinforcements.

| Setting | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| Campaign name | Recruit | Officer | Commander | Admiral |
| AI income | 100% | 115% | 130% | 150% |
| AI build speed | 100% | 110% | 130% | 150% |
| Damage its units take | 100% | 100% | 65% | 50% |
| Damage its buildings take | 100% | 100% | 82% | 75% |
| Damage it does | 100% | 100% | 110% | 120% |
| AI orders per minute | 30 | 70 | 140 | 200 |
| Reaction to a threat | 6 s | 2 s | 1 s | 1 s |
| Looks ahead | 40 s | 60 s | 90 s | 100 s |
| Plans compared at each look | 10 | 40 | 60 | 80 |
| Units away from home at once | 10 | All | All | All |
| Misjudges a plan by up to | 30 points | 5 points | Nothing | Nothing |
| Learns during the match | Nothing | Nothing | How hard you hit, and where you go at each tide | Same as Hard |
| First attack | After 8:00 | After 5:00 | After 3:00 (Rusher: 2:00) | After 3:00 (Rusher: 2:00) |
| Largest attack wave | 16 supply | 40 supply | 70 supply, plus harassment | 90 supply, plus harassment |
| Vents it expands to | 2 | 4 | Every vent it can hold | Every vent it can hold |
| Unit abilities | Never | Surge Boost | All, timed | All, timed |
| Target choice | By its units | By its units | By its units; hunts haulers | By its units; hunts haulers |
| Repairs | Never | Below 35% health, when it can spare them | Below 40% health, when it can spare them | Same as Hard |
| Tide play | Forgets it; its units have to save themselves | Arrives when the ground opens and leaves in time | Plans for the next tide | Plans for the next tide |
| Counter-building | None | Adds anti-air after it sees aircraft | Scouts every 60 s and counters your army mix | Same as Hard |
| Doctrine cards | One, used at random | Two, used sensibly | Three, held for the best moment | Three, held for the best moment |
| Superweapon | Never builds one | Builds one after 18:00; fires at production | Builds one when Tier 3 opens; fires at army clumps before a push | Same as Hard |
| Campaign: enemy damage and health | 75% and 80% | 100% | 115% and 115% | 115% and 115% |
| Campaign: your income | 125% | 100% | 100% | 100% |
| Campaign: mission timers | +50% | As designed | -15% | -15% |
| Campaign: enemy reinforcements | 50% | 100% | 125% | 150% |

**How the computer commands.** It has no script. Each time it looks, it sorts all units into groups and plays many plans forward in a rough copy of the match: groups drive, meet, shoot, take vents, run from the sea and repair. It orders the plan that leaves it with the most points and the most army. Hard and Admiral also look for the enemy's best answer before they change a plan. The plans are cheap guesses, so the computer can be surprised, and it sees nothing that a player cannot see.

It corrects itself during the match. When a fight costs more than expected it treats your army as more dangerous, and when it costs less it grows bolder. It judges by all its fights together, because one says little. It remembers which vents you hold at each stage of the tide and expects you there next time. A personality that falls behind is swapped for another.

| AI personality | How it plays |
| --- | --- |
| Turtle | Spares its units. Walls the base with defences, techs fast and wins with its superweapon and Tier 3 units. |
| Rusher | Trades units for ground. Spends everything on cheap units and attacks early and often; weak if it is held off. |
| Tide-timer | Plays for what it holds when the tide turns. Builds for its faction’s best phase and launches its waves as that phase begins. |

Any personality can run at any difficulty. Admiral is available in the campaign and in skirmish. It gets the most help, and a weapon of mass destruction still hits it with full force.

**In matches with bases** a simpler opponent plays for now. It pays for everything and sees only what its units and buildings see. What the levels get beside that is in the table above and in `Bonus.With`. With it Admiral won 16 of 16 matches against Hard, 8 of 8 alone against two of them and 2 of 8 against three; Hard won 16 of 16 against Medium. It builds from a fixed list, replaces what it loses, takes the vents of its own half with two hovercraft, collects salvage at Ebb and sends its army to whatever is attacked. It attacks with tanks when the flats fall dry, and a large army goes for the War Hangar or the Harbour Command instead of the nearest building. While the sea keeps the tanks at home, four or more hovercraft raid extractors that nobody guards. If it did not dare to attack during an Ebb, a smaller army will do at the next one. The levels differ in how often it looks (every 6, 4, 2 or 2 s), how long it rests between buildings (25, 15, 8 or 1 s), how much it values quick units (Easy and Medium only look at guns, Hard sees some of it, and Admiral knows that whoever is quick is where he is needed), how many extractors it wants (3, 4, 6 or 6), and how large an army it keeps for each of them. Admiral keeps half as much guard again as Hard for each extractor before it builds on, and lets no money lie: for each 3,000 brine-fire above the first 3,000 it lets its buildings work on one more thing at once (up to 8, as every player can), builds more factories, turrets and extractors, keeps a larger army, and sends a third of a very large one to a second place at the same time. It gets used to wealth one step every 150 s. **With unlimited money every level grows, and none has a fixed limit** (`Builder.Growth.cs`). At each look it asks how strong the enemies are that it has seen, how much they may have grown since then, and who stands at its door. From that follow the army it needs, how many factories, yards, airfields and barracks, on how much each works at once (up to 8, as for every player), how many guns, and when another base is wise: when nobody attacks, every base has a factory and two guns, and the army is a match for what it knows of. The new base comes with a base vehicle, to the best place at least 200 m from the others. What makes a level easier is how it judges:

| | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| Time to learn the next step of being rich | 300 s | 120 s | 90 s | 75 s |
| How strong it wants to be against what it has seen | 50% | 120% | 150% | 200% |
| How much it expects an unseen enemy to grow in a minute, in units of 550 brine-fire | 2 | 8 | 14 | 20 |

All players together stay near 1,200 units and buildings, so that a match does not stutter: who has his share makes no more until he has lost some, and attacks with most of what he has. A full army does not sit and wait: with nearly half of it he attacks at every tide, because what falls is there again in a minute. Two rich computers of neighbouring levels seldom finish each other in half an hour (December 26, 2026: Medium beat Easy in 10 to 16 minutes; Hard against Medium and Admiral against Hard stayed open after 26 to 30 minutes on Salt Coast, Great Delta and Northern Fjords). With earned money each level beat the one below in 12 of 12 matches.

With earned money, Easy keeps at most 16 supply and sends 8 at once (more on the big maps while money lies idle, see below), builds no ships, never raids, collects no salvage and never repairs. Against a person it is gentler: 5 until minute 12 and one more every two minutes after that, whatever money lies idle and nothing that is dearer than what is left of this, 30 s of rest for a factory after each unit (18 s otherwise), aircraft from minute 18, a giant or a big weapon from minute 30, and its hovercraft stay on their own half. With unlimited money the numbers in its column above are then 360 s, 25% and 1. See [first-hour.md](first-hour.md#easy-for-a-beginner). A computer that plans takes its place in wave 3.

**With several enemies** it wants up to 3, 7, 9 or 11 extractors, by level. It picks one player and stays with him for some minutes. Near and weak ones attract it, and whoever attacks it or an ally comes first. It looks for somebody else when two others already press him or when its last army came to nothing. Whoever has a person as a friend prefers his enemy, and the person shows whom he fights by where he sends his units. Of computers among themselves Easy and Medium take an enemy each until one of them is falling, and from Hard on one chooses for all, and with every tide he may like another one better. All it knows of the others is what its side has seen and what everybody hears: who holds how many vents and who is out. On the big maps every level builds more when money that it earned lies idle, as an Admiral does in every match. And as soon as it has two extractors and more than 2,500 brine-fire, the first factory and the first barracks come before the next vent. On a map that is too large to cross in one Ebb its army waits for the next on dry ground on the way.

**With more than two players it finishes what it begins** (Medium, Hard and Admiral; Easy and matches of one against one play as before). On main 84% of its attacks were one to three units, and two thirds of the money it sent came home without a fight. Now:

- It attacks together: with at least 60% of its own land army and more than it fears to meet, but it never waits for more than 30 (a tank is about 2). For each tide in which it did not dare it asks for a quarter less. New units follow in groups of at least 6, not one by one.
- It goes by dry roads at any tide when the map has them, and leaves units at home that are too slow for the way.
- Whoever is nearly beaten attracts it most. With a clear lead it shoots at the buildings that make something, because a player is out when he has none left, and its damaged tanks stay.
- With four players or fewer left, the army gathers 200 to 350 m before its target first, never nearer than 200 m to the home of its enemy, and in the same place as long as a group stands there, and what is left of a beaten army goes back there.
- **How long it takes** (December 28, 2026, four on Hard on Storm Coast with giants, places and the slow sea, 60 matches): 38 were over by minute 60, 50 by minute 70 and 56 by minute 90. Nobody hides a last building: both still have whole bases, and the ways are 1,000 to 1,500 m long. Less waiting before the attack, less fear of many vents, bolder bombers and fewer idle ships were all tried and end no more matches.
- When the loser has built again somewhere else it sends more scouts, and hovercraft take a yard in the water.
- It wants two more extractors for each player who is out. Raids are up to six units.
- A yard that finds no place at the water is given up, and the money comes back.

It still pays for everything and knows only what its side has seen. Measured on December 26, 2026, Medium, 50 minutes at most, the same seeds before and after:

| Match | Over, before | Over, now | Within 40 min, before | Within 40 min, now | Players out at minute (middle match), before | Now |
| --- | --- | --- | --- | --- | --- | --- |
| Eight teams, Salt Coast | 5 of 48 | 38 of 48 | 0 | 23 | 17, 20, 24, 26, 33, 38 | 11, 14, 18, 22, 26, 31 |
| Eight teams, Great Delta | 2 of 32 | 19 of 32 | 0 | 8 | 16, 19, 25, 30, 35, 42 | 12, 15, 18, 23, 29, 35 |
| Four teams, Salt Coast | 9 of 24 | 22 of 24 | 3 | 19 | 23, 32 | 18, 24 |
| Four teams, Storm Coast | 18 of 24 | 22 of 24 | 12 | 19 | 18, 27 | 17, 22 |
| Three teams, Salt Coast | 28 of 48 | 42 of 48 | 15 | 35 | 19 | 17 |
| Four against four, Salt Coast | 9 of 16 | 15 of 16 | 8 | 14 | | |
| Eight teams of Admirals, Salt Coast | 13 of 16 | 16 of 16 | 9 | 11 | 8, 10, 16, 16, 20, 27 | 7, 9, 12, 14, 17, 22 |

The last duel takes longest: two equal economies need 6 to 10 minutes for it. The levels keep their order: one Hard against three on Medium won 19 of the 22 matches that ended, one Medium against three on Easy 24 of 24.

**In the race for vents** there is no income: Easy gets one tank less in each wave of four units and may have 30 units at once, you 36, and Admiral gets one unit more and may have 42. The rows about income, build speed, first attack, wave size, number of vents, counter-building, haulers, cards and superweapons describe the full game and start to count when bases exist.

## Factions and countries

> Replaced by [Two unions, ten countries](countries.md). The units below stay as the shared armies: Concord becomes NATO, Ironward becomes the Soviet Union, and Meridian's models become special units.

Each faction plays differently, and each of its three countries adds one national bonus and one unique unit or doctrine card that no other country has.

| Faction | Strength | Best phase | Weakness | Reliability |
| --- | --- | --- | --- | --- |
| Concord of Free Harbours | Precision, air power, shields | Rising and Falling | Expensive, thin armour, power hungry | High: almost nothing jams or misses |
| Ironward Union | Mass, armour, static defence | Ebb | Slow to react, weak anti-air until Tier 2 | Medium: flamers and flak overheat; lower hit chance |
| Meridian Compact | Mobility, navy, transforming units | Flood | Fragile Hull-armoured buildings; vehicles 10% slower on dry high ground; barges cannot anchor there | High at sea |

| Faction | Country | National bonus | Unique | Shines in | Balance points |
| --- | --- | --- | --- | --- | --- |
| Concord | **Valemont Free Port** | Merchant Fleet: Naval Yards build ships 15% faster. Tankers carry 10% more brine-fire on water routes. | Unit: **Gilded Lamplighter**. Replaces the Lamplighter at the same cost. Its Flare also reveals submerged units in the area for 10 s. | Mid game, naval maps | 4 + 3 = 7 |
| Concord | **Aurelian Isles** | Sky Lanes: Aircraft cost 10% less. Airfields rearm Kestrels twice as fast. | Doctrine card: **Wing Patrol**. Tier 2, 8 charge. Two Kestrels guard a 60 m area for 45 s, then leave. | Mid to late game, open maps | 4 + 3 = 7 |
| Concord | **Northmark Federation** | Cold Steel: Halberds take 10% less damage. Units in wading depth lose only half the usual speed (15% instead of 30%). | Unit: **Frostline Halberd**. Replaces the Halberd at 1,150 BF. Its cannon fires AP cryo shells (130 damage) that slow targets by 25% for 3 s, instead of Energy lance bolts. | Mid game, land maps | 3 + 4 = 7 |
| Ironward | **Kessel Directorate** | State Industry: Structures assemble 15% faster. | Doctrine card: **Five-Year Quota**. Tier 2, 10 charge. For 60 s, Foundries and Conscript Halls build 30% faster and every unit finished during it starts at Veteran rank. | Early to mid game | 4 + 3 = 7 |
| Ironward | **Grau Marches** | Border Works: Defences have 20% more health. | Unit: **Rampart Bulwark**. Replaces the Bulwark at the same cost. Ram is replaced by Entrench: it digs in as a pillbox, taking 40% less damage with 25% more range until it moves (3 s). | Defence and sieges | 3 + 4 = 7 |
| Ironward | **Steppe Combine** | Open Roads: Haulers carry 25% more. | Unit: **Tachanka Mule**. Replaces the Mule at 650 BF. 20% faster, carries 4 instead of 6, and adds a rear rocket pod: HE 60 x 4 every 8 s, 60 m. | Early raids at Ebb | 4 + 3 = 7 |
| Meridian | **Jade Strait League** | Safe Anchorage: Ships repair 1% of their health per second after 5 s without moving. | Doctrine card: **Toll Chain**. Tier 2, 8 charge. Stretches a 60 m chain boom across water for 40 s. Surface ships cannot cross it; submarines can. | Naval control | 4 + 3 = 7 |
| Meridian | **Coral Sultanate** | Reef Mines: Tidecallers cost 20% less and their Drifting Mines recharge 20% faster. | Unit: **Pearl Diver**. Replaces the Reefhand at 300 BF. Adds a limpet charge: plants on a ship or a water structure and deals 300 AP after 5 s. One charge, restocks at a Dojo Barge. | Mid game ambushes | 3 + 4 = 7 |
| Meridian | **Monsoon Republic** | Early Storms: Stormglass unlocks at Tier 2 (with a Research Pagoda, no charter needed). | Doctrine card: **Monsoon Front**. Tier 2, 10 charge. Rain over a 120 m area for 30 s: enemy aircraft fly 30% slower, Fire weapons deal half damage and vision drops 30%. | Mid game power spike | 5 + 2 = 7 |

**How the balance works.** Every country package is budgeted at 7 balance points: the bonus and the unique are each rated 1 to 5 for how often and how much they matter, and the two must add up to 7. A unique unit always replaces a standard one, so the country gains a trick and loses the original. Monsoon’s early Stormglass scores 5, so its card is the weakest. Retune in playtests if a country’s win rate drifts more than 3 percentage points from its faction’s average.

## Superweapons and weapons of mass destruction

Each faction gets three Tier 3 strategic weapons: a superweapon building and two doctrine cards, a tide tool and a mass-destruction strike. Every one of them is announced to every player before it hits.

- **Superweapons** cost 5,000 BF and 60 power, one per player. They are visible to all players from the moment they are built, and take 7:00 to charge, then 7:00 again after each strike. Low power pauses the charge.
- **They never one-shot a command structure**: one strike leaves it at least 30% of its max health.
- **Superweapon damage is true damage**: it ignores armour class, the structure modifier and cover.
- **Everyone gets warned**: every superweapon and mass-destruction card shows its target to every player before it lands, between 5 and 10 s ahead.
- **Tide tools** (Sea Wall, Drain, Spring Surge) are Tier 3 doctrine cards that work only while you own their building: the Sea Wall Pylon, the Pump Works or the Surge Turbines upgrade, 2,000 BF each. One use per tide cycle.
- **Skirmish setting**: superweapons can be switched off in the lobby; mass-destruction cards then go too.

| Superweapon | Faction | Charge | Warning | Effect | Damage | Counterplay |
| --- | --- | --- | --- | --- | --- | --- |
| **Halo Array** | Concord | 7:00 | 5 s: a burn line preview appears for every player. | An orbital mirror burns a 9 m wide beam for 10 s. You steer it by dragging, at up to 8 m/s. | 600 per second to everything under the beam core, falling to 150 at the edge, 4.5 m from the centre. Burning ground for 8 s after (20 Fire DPS). | Scatter: the beam moves at 8 m/s, so Skiff Lancers and Tankers can outrun it, but most tanks, the Anvil and walkers cannot. Aegis Overcharge halves the damage. |
| **Quake Hammer** | Ironward | 7:00 | 10 s: the drill tunnels towards the target and a ground tremor shows the spot to every player. | A burrowing charge collapses a 40 m circle. The ground stays rubble for 2 minutes: rough terrain, no building. | Structures take 3,000; units take 1,200 at the centre, falling to 300 at the edge. Bridges and piers inside are destroyed. | Move units out in the 10 s warning. Structures cannot move, so spread the base. A Tinker can clear the rubble early. |
| **Maelstrom Engine** | Meridian | 7:00 | 5 s: the water starts to spin at the target. | A whirlpool 45 m across forms on any water or flooded tile for 15 s, pulling everything on or in the water towards its 12 m eye. | Pull 4 m/s. Units in the eye take 400 per second; ships and swimmers that stay there 3 s sink. Water structures take 300 per second. Dry land and aircraft are untouched. | Fight on dry ground, or keep fleets moving: units faster than 4 m/s can sail out. At Ebb there is far less water to target. |

**Concord doctrine cards**

| Card | Tier | Charge | Cooldown | Effect |
| --- | --- | --- | --- | --- |
| Recon Sweep | 1 | 4 | 60 s | Reveals a 60 m circle for 10 s, including submerged units. |
| Precision Drop | 1 | 6 | 90 s | The next prefab lands instantly and is not fragile while settling. |
| Field Repairs | 1 | 6 | 90 s | Repair drones restore 25% health to units within 30 m over 10 s. |
| Air Cover | 2 | 8 | 120 s | Two fighters patrol a 60 m area for 30 s and engage aircraft. |
| Shield Burst | 2 | 10 | 120 s | Units within 25 m gain a 400 HP shield for 15 s. |
| Spotter Satellite | 2 | 8 | 120 s | Marks a 40 m area for 20 s: enemies there take 15% more damage. |
| Sea Wall | 3 | 12 | 300 s | Tide tool (needs the Sea Wall Pylon): raises a 160 m barrier that keeps one zone dry through the next Flood. |
| **Prism Lance** | 3 | 24 | 240 s | Mass destruction. Three orbital lances strike a 50 m area after a 5 s warning: 1,500 Energy each within 12 m. |
| Evacuation | 3 | 10 | 180 s | Skylifts lift up to 6 selected units to any point in radar range over 12 s. |

**Ironward doctrine cards**

| Card | Tier | Charge | Cooldown | Effect |
| --- | --- | --- | --- | --- |
| Reserve Call | 1 | 5 | 90 s | A free Conscript Line marches in from your nearest Conscript Hall. |
| Rampart Line | 1 | 6 | 90 s | Instantly raises a 30 m line of sandbags and tank traps. |
| Overtime | 1 | 6 | 120 s | Production +50% for 20 s. |
| Steam Smoke | 2 | 6 | 90 s | Covers a 50 m area in smoke for 20 s: no line of sight in or out. |
| Artillery Barrage | 2 | 10 | 150 s | Off-map guns fire 20 HE shells (200 each) into a 40 m circle over 10 s. |
| Armour Plating | 2 | 8 | 120 s | Vehicles within 30 m take 25% less damage for 20 s. |
| Drain | 3 | 12 | 300 s | Tide tool (needs the Pump Works): drains a 70 m lowland zone 30 s early. |
| **Iron Rain** | 3 | 24 | 240 s | Mass destruction. Zeppelin bombers carpet-bomb a 150 m line after a 6 s warning: 30 bombs, 300 HE each in 6 m. |
| Total Mobilisation | 3 | 10 | 180 s | For 30 s every infantry unit moves 30% faster and fires 20% faster. |

**Meridian doctrine cards**

| Card | Tier | Charge | Cooldown | Effect |
| --- | --- | --- | --- | --- |
| Fog Bank | 1 | 5 | 90 s | A 50 m fog zone for 25 s: your units inside are invisible while still. |
| Riptide | 1 | 6 | 90 s | Pushes or pulls every ship in a 40 m area up to 30 m. |
| Weigh Anchor | 1 | 6 | 120 s | All your structures sail at double speed for 20 s. |
| Squall Line | 2 | 8 | 120 s | Grounds aircraft in a 60 m area for 12 s. |
| Current Shift | 2 | 8 | 120 s | Your ships and swimmers move 30% faster for 30 s. |
| Coral Wall | 2 | 10 | 150 s | Raises a reef that blocks ground movement across a 40 m line of shallow water for 45 s. |
| Spring Surge | 3 | 12 | 300 s | Tide tool (needs Surge Turbines): floods one 70 m lowland zone for 30 s at any phase. |
| **Typhoon** | 3 | 24 | 240 s | Mass destruction. A 40 m storm crosses 200 m in 20 s after a 6 s warning: 80 Energy per second to everything inside, aircraft grounded, ships pushed. |
| Ghost Fleet | 3 | 10 | 180 s | Six decoy ships appear on enemy radar and sail where you send them for 30 s. |

## Concord of Free Harbours: units

Concord units are expensive and precise: high hit chances, Energy weapons that punish heavy armour, and the best aircraft.

| Unit | Tier | Cost | Build | Supply | Health | Armour | Speed | Sight | Built at |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Warden** | 1 | 200 BF | 8 s | 1 | 125 x 3 | Infantry | 3.2 m/s | 70 m | Garrison |
| **Gull** | 1 | 300 BF | 10 s | 1 | 180 | Air | 22 m/s | 110 m | Harbour Command |
| **Tanker** | 1 | 600 BF | 12 s | 1 | 700 | Light | 9.5 m/s | 50 m | War Hangar |
| **Skiff Lancer** | 1 | 700 BF | 10 s | 1 | 420 | Light | 13 m/s | 75 m | War Hangar or Naval Yard |
| **Halberd** | 2 | 1,100 BF | 16 s | 2 | 1,200 | Heavy | 6.5 m/s | 70 m | War Hangar |
| **Kestrel** | 2 | 1,400 BF | 22 s | 2 | 650 | Air | 42 m/s | 90 m | Airfield |
| **Lamplighter** | 2 | 1,300 BF | 19 s | 3 | 1,500 | Hull | 8 m/s | 90 m | Naval Yard |
| **Skylift** | 1 | Free | — | 0 | 900 | Air | 16 m/s | 60 m | Automatic |
| **Aegis Walker** | 3 | 2,400 BF | 40 s | 4 | 2,600 + 1,500 shield | Heavy | 4.2 m/s | 80 m | War Hangar |
| **Prism Carrier** | 3 | 2,800 BF | 45 s | 6 | 4,200 | Hull | 6 m/s | 110 m | Naval Yard |

| Unit | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Warden | Service rifle | Bullet | 14 | 0.6 s | 45 m | — | 85% | ground | 23 vs Infantry |
| Skiff Lancer | Twin lance guns | Energy | 32 x 2 | 1.2 s | 50 m | — | 80% | ground, ships | 67 vs Heavy |
| Halberd | Lance cannon | Energy | 120 | 2.5 s | 55 m (77 m locked down) | 1 m | 88% | ground, ships | 60 vs Heavy |
| Kestrel | Gyre missiles (air mode) | AP | 90 | 0.35 s | 70 m | — | 95% | air | 257 vs Air |
| Kestrel | Guided bombs (strike mode) | HE | 450 | 1.5 s | 15 m (drop) | 6 m | 90% | ground, ships | 300 vs Infantry |
| Lamplighter | Twin 76 mm deck gun | AP | 70 x 2 | 2 s | 70 m | — | 85% | ground, ships | 70 vs Heavy |
| Aegis Walker | Pulse point-defence | Energy | 25 | 0.5 s | 45 m | — | 95% | air, missiles | 38 vs Air |
| Prism Carrier | Prism drones (16) | Energy | 9 | 0.5 s | 25 m from each drone, leash 120 m | — | 95% | ground, ships, air | 22 vs Heavy |

### Warden · Rifle infantry

- **Moves**: Foot; turns 360°/s. Swims when caught by the water.
- **Squad**: 3 soldiers. Cost and supply are per squad; health is per soldier.
- **Ability · Folding Barricade (F)**: Plants a 3 m barricade (400 HP, Light) for 45 s. Units behind it take 60% less Bullet damage. Cooldown 30 s.
- **Reliability**: High. 85% hit chance on moving targets, no jams.
- **Crush**: Crushed by tracked and legged vehicles. **On death**: No wreck.
- **Requires**: Garrison. **Model**: `concord/units/warden`
- **AI · targets**: Guard by default. Infantry, then Light vehicles; Heavy only when nothing else is in range. Stops to fire and holds about 40 m from its target, just inside its 45 m range.
- **AI · movement**: Takes cover within 10 m whenever it stops: sandbags, craters, trees or buildings. Swims to the nearest shore when caught by the water.
- **AI · ability**: Folding Barricade, autocast on: plants the barricade between itself and the shooter when it takes Bullet fire with no cover within 10 m.
- **AI · team**: Answers calls for help within 30 m and garrisons on order. Steps aside for vehicles.

### Gull · Scout drone

- **Moves**: Rotor; turns 180°/s. Unaffected by the tide.
- **Ability · Sonar Buoy (F)**: Drops a buoy that reveals submerged units within 40 m for 60 s. Cooldown 45 s.
- **Reliability**: High. Unarmed; flies at 12 m, so every anti-air weapon can reach it.
- **Crush**: Cannot be crushed. **On death**: Falls; no wreck.
- **Requires**: Harbour Command. **Model**: `concord/units/gull`
- **AI · targets**: Guard by default. Unarmed: it spots for the team. Keeps 20 m outside the range of any anti-air it has seen, and circles its guard point at 30 m.
- **AI · movement**: Flies at 12 m over terrain and water. Ignores the tide.
- **AI · ability**: Sonar Buoy, autocast off: when on, it drops a buoy whenever it passes over deep water with no buoy within 40 m.
- **AI · team**: Built at the Harbour Command; with auto-repair on it returns there below 30% health.

### Tanker · Resource hauler

- **Moves**: Wheeled, amphibious; turns 90°/s. Drives on land and floats on water, so it can haul across flooded flats.
- **Cargo**: 500 BF per trip.
- **Ability · Ballast Dump (F)**: Drops the cargo as a salvage pile and gains 50% speed for 6 s. Cooldown 40 s.
- **Reliability**: High. Unarmed and fast; floats at 6 m/s on water.
- **Crush**: Crushed by tracked heavy units. **On death**: Wreck spills half its cargo as salvage.
- **Requires**: War Hangar. **Model**: `concord/units/tanker`
- **AI · targets**: Hold Fire by default. Unarmed. Runs the hauler loop between Brine Extractors or salvage fields and the Harbour Command.
- **AI · movement**: Plans across water as freely as land, so it floats over flooded flats instead of waiting for Ebb.
- **AI · ability**: Ballast Dump, autocast on: dumps the cargo and sprints when it is loaded, under fire and below 30% health.
- **AI · team**: Flees to the nearest defence or army group when attacked and returns to work after 10 s without damage.

### Skiff Lancer · Amphibious hover raider

- **Moves**: Hover; turns 140°/s. Hovers over land and water at full speed at every phase.
- **Ability · Surge Boost (F)**: +60% speed for 4 s and ignores the wading slow. Cooldown 20 s.
- **Reliability**: High. 80% hit chance while both units move.
- **Crush**: Crushed by tracked heavy units on land. **On death**: Small wreck, 105 BF salvage.
- **Requires**: War Hangar or Naval Yard. **Model**: `concord/units/skiff-lancer`
- **AI · targets**: Guard by default. Heavy, then Light, then ships; haulers score 50% higher as raid targets. Fires on the move at full hit chance. Its thin armour makes it avoid tanks alone and join in when others draw the fire.
- **AI · movement**: Hovers over land and water at every phase, so its routes cut straight across the flats.
- **AI · ability**: Surge Boost, autocast on: when the 2.5 s it saves would spare the skiff, or win it, enough: getting out of fire, or closing in for a kill.
- **AI · team**: Repairs at a War Hangar or Naval Yard when auto-repair is on.

### Halberd · Main battle tank

- **Moves**: Tracked; turns 60°/s, turret 90°/s. Leave the flats before Flood: swamped in shallow water.
- **Ability · Lock Down (F)**: Cannot move; range +40% and accuracy +10% while locked. 2 s to lock or unlock.
- **Reliability**: High. 88% hit chance on moving targets.
- **Crush**: Crushes infantry, fences and sandbags. **On death**: Wreck, 165 BF salvage.
- **Country variant**: Northmark Federation builds the **Frostline Halberd** instead (see Factions and countries).
- **Requires**: War Hangar, Radar Uplink. **Model**: `concord/units/halberd`
- **AI · targets**: Guard by default. Heavy, then ships, then Light; it drives over infantry rather than shooting them. Fires on the move at full hit chance and leads moving targets.
- **AI · movement**: Avoids flats that will flood before it arrives. On Aggressive it drives through enemy infantry to crush them.
- **AI · ability**: Lock Down, autocast off: when on, it locks when the longer reach is worth more than the best place it could drive to, counting the 2 s each way. It unlocks when that is no longer so, when ordered to move or after 5 s without a target. It never locks where it would have to leave for the tide within 20 s, and never undoes a lock the player ordered.
- **AI · team**: Keeps 6 m spacing in formation and slows rather than crush its own infantry.

### Kestrel · Strike fighter

- **Moves**: Jet; turns 120°/s. Unaffected by the tide; Stormglass squalls ground it.
- **Ability · Switch Payload (F)**: Swaps between anti-air missiles and guided bombs at the Airfield. 4 s.
- **Gyre missiles (air mode)**: 8 missiles per sortie, then returns to rearm.
- **Guided bombs (strike mode)**: 2 bombs per sortie, then returns to rearm.
- **Reliability**: High. Ammunition, not reload, limits it: it must land to rearm (12 s).
- **Crush**: Cannot be crushed. **On death**: Crashes; 25% chance the wreck burns for 8 s.
- **Requires**: Airfield. **Model**: `concord/units/kestrel`
- **AI · targets**: Aggressive by default. Air mode: aircraft. Strike mode: the ordered target, or the largest ground group within 30 m of it. Makes attack runs at 42 m/s inside a 30° nose cone, then breaks away and loops. It returns to rearm when empty or below 25% health.
- **AI · movement**: Cannot hover: circles its guard point at 60 m when idle. Routes to a strike avoid known Flak and Skyguard positions (path cost +200% in their range).
- **AI · ability**: Switch Payload: by order only.
- **AI · team**: Never fights more than 150 m from its guard point unless ordered. Lands on a free Airfield pad to rearm in 12 s.

### Lamplighter · Support frigate

- **Moves**: Naval, draft 1.1 m; turns 40°/s, turret 70°/s. Needs 1.1 m of water. Beached in the flats at Ebb: fires but cannot move.
- **Ability · Flare (F)**: Blinds enemy defences within 30 m of the target point for 6 s: they cannot fire. Range 90 m. Cooldown 40 s.
- **Reliability**: High. 85% hit chance on moving targets.
- **Crush**: Rams nothing; cannot be crushed. **On death**: Sinks; the wreck becomes 195 BF of salvage on the seabed at the next Ebb.
- **Country variant**: Valemont Free Port builds the **Gilded Lamplighter** instead (see Factions and countries).
- **Requires**: Naval Yard, Radar Uplink. **Model**: `concord/units/lamplighter`
- **AI · targets**: Guard by default. Ships, then Heavy, then Light, then infantry ashore. Fires on the move at full hit chance, and keeps about 60 to 70 m from tanks, where they cannot answer.
- **AI · movement**: Keeps to water at least 1.1 m deep at its arrival time. At the Falling warning it heads for a channel unless on Hold Position.
- **AI · ability**: Flare, autocast on: fires at the largest group of enemy defences within 90 m when allies are attacking them. The Gilded Lamplighter also fires it where a torpedo came from in the last 10 s.
- **AI · team**: Escorting another ship, it keeps 20 m off that ship's seaward side.

### Skylift · Prefab transport VTOL

- **Moves**: Rotor; turns 60°/s. Unaffected by the tide.
- **Ability · Hold Drop (F)**: Hovers with its prefab until released, so the landing can be timed. Up to 20 s.
- **Reliability**: High. Cannot be built or ordered to fight; one arrives with each structure you buy.
- **Crush**: Cannot be crushed. **On death**: If shot down while carrying, the prefab is lost and 50% of its cost is refunded.
- **Requires**: Nothing; one comes with every prefab. **Model**: `concord/units/skylift`
- **AI · targets**: Hold Fire by default. Unarmed. Flies from the Harbour Command to the drop point and back, then leaves. It cannot be given other orders.
- **AI · movement**: Flies at 25 m and avoids known anti-air (path cost +300% in its range).
- **AI · ability**: Hold Drop: by order. It hovers over the site until released or for up to 20 s.
- **AI · team**: If the drop footprint is blocked, it waits while the units on it step aside.

### Aegis Walker · Shield generator walker

- **Moves**: Legged, amphibious; turns 45°/s. Walks through shallow water and along the seabed of deep water at half speed.
- **Ability · Overcharge (F)**: For 6 s, shields in its bubble absorb all damage (half from the Halo Array). Then the Aegis shuts down for 10 s: no shields, no movement.
- **Pulse point-defence**: Shoots down incoming missiles and rockets.
- **Reliability**: High. The shield bubble (30 m) gives every ally inside a 300 HP shield that recharges at 30 HP/s after 4 s without damage.
- **Crush**: Crushes infantry and light vehicles. **On death**: Collapses; wreck, 360 BF salvage.
- **Requires**: War Hangar, Research Spire. **Model**: `concord/units/aegis-walker`
- **AI · targets**: Guard by default. Point defence: incoming missiles and rockets first, nearest to impact first, then aircraft. Stands 10 m behind the centre of the group it guards, so the 30 m bubble covers as much of it as possible.
- **AI · movement**: Walks through shallow water and along the seabed of deep water at half speed; it cannot fire on the seabed. Climbs cliff faces at half speed.
- **AI · ability**: Overcharge, autocast off: when on, it fires when shields in its bubble are about to lose more than 3,000 HP in 2 s, such as at a superweapon, Prism Lance or barrage warning.
- **AI · team**: Shields every own and allied unit inside the bubble, but not structures.

### Prism Carrier · Drone carrier

- **Moves**: Naval, draft 1.6 m; turns 25°/s. Needs 1.6 m of water; keep it in channels at Ebb.
- **Ability · Recall Drones (F)**: Drones return and orbit the carrier for 12 s, shooting down 60% of incoming shells, missiles and torpedoes.
- **Prism drones (16)**: Per drone. 16 drones give 288 DPS in total; each drone has 60 HP and is rebuilt every 3 s.
- **Reliability**: High. Drones never miss, but every lost drone costs damage until it is rebuilt.
- **Crush**: Cannot be crushed. **On death**: Sinks; wreck becomes 420 BF of salvage at the next Ebb.
- **Requires**: Naval Yard, Research Spire. **Model**: `concord/units/prism-carrier`
- **AI · targets**: Guard by default. Drones: Heavy first; each drone picks its own target within 25 m of itself. Launches drones as soon as an enemy is in sight and keeps 90 m from enemy ships, inside the 120 m leash. Drones spread over up to 4 targets.
- **AI · movement**: Needs 1.6 m of water and avoids flats that will drain before it arrives.
- **AI · ability**: Recall Drones, autocast on: when 2 or more shells, missiles or torpedoes are inbound to the carrier.
- **AI · team**: During a recall, its drones also shoot down torpedoes aimed at allied ships within 30 m.

## Concord of Free Harbours: structures

Concord structures arrive as prefabs, so a base can appear anywhere in radar range, but every building draws heavily on power. Until the Garrison comes with the infantry, the War Hangar, the Naval Yard and the Sentinel Turret need a Fusion Plant instead.

| Structure | Tier | Cost | Build | Health | Armour | Power | Footprint | Requires | Role |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Harbour Command** | 1 | Start; 3,500 BF more | 60 s | 5,000 | Heavy | +20 | 26 x 26 m | — | Command structure |
| **Fusion Plant** | 1 | 700 BF | 15 s | 1,600 | Heavy | +50 | 12 x 9 m | Harbour Command | Power |
| **Garrison** | 1 | 500 BF | 15 s | 1,800 | Heavy | -5 | 16 x 12 m | Harbour Command | Infantry production |
| **War Hangar** | 1 | 1,800 BF | 30 s | 3,000 | Heavy | -15 | 19 x 24 m | Garrison | Vehicle production |
| **Brine Extractor** | 1 | 1,200 BF | 20 s | 1,500 | Heavy | -5 | 10 x 10 m | Harbour Command; a vent you hold | Resource extraction |
| **Naval Yard** | 1 | 1,600 BF | 30 s | 3,200 | Hull | -15 | 30 x 26 m, on water | Harbour Command | Ship production |
| **Airfield** | 2 | 1,500 BF | 30 s | 2,400 | Heavy | -20 | 40 x 14 m | Radar Uplink | Aircraft production |
| **Radar Uplink** | 2 | 1,000 BF | 25 s | 1,800 | Heavy | -20 | 8 x 8 m | War Hangar | Tier 2 tech, radar |
| **Research Spire** | 3 | 2,500 BF | 45 s | 2,600 | Heavy | -30 | 15 x 15 m | Radar Uplink; two vents held | Tier 3 tech |
| **Sentinel Turret** | 1 | 800 BF | 15 s | 1,600 | Heavy | -10 | 6 x 6 m | Garrison | Anti-armour defence |
| **Skyguard Battery** | 2 | 900 BF | 15 s | 1,400 | Heavy | -10 | 6 x 6 m | Radar Uplink | Anti-air defence |
| **Sea Wall Pylon** | 3 | 2,000 BF | 40 s | 3,000 | Heavy | -40 | 6 x 6 m | Research Spire; limit 1 | Tide control |
| **Halo Array** | 3 | 5,000 BF | 60 s | 4,500 | Heavy | -60 | 28 x 28 m | Research Spire; limit 1 | Superweapon |

| Structure | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel Turret | Twin lance | Energy | 90 x 2 | 2 s | 70 m | — | 90% | ground, ships | 112 vs Heavy |
| Skyguard Battery | Skyguard missiles | AP | 70 x 8 | 6 s | 95 m | — | 95% | air | 93 vs Air |

- **Harbour Command**: Queues every Concord structure as a prefab, builds Gulls, and gives radar range for drops. Sees 150 m. The match starts with one; more can be dropped for 3,500 BF after a War Hangar. Model `concord/structures/concord-hq`.
- **Fusion Plant**: Provides 50 power. Destroyed: explodes for 300 HE within 12 m. Model `concord/structures/concord-power`.
- **Garrison**: Builds Wardens. Model `concord/structures/concord-barracks`.
- **War Hangar**: Builds Tankers, Skiff Lancers, Halberds and, at Tier 3, Aegis Walkers. Vehicles within 25 m repair at 1% health per second. Model `concord/structures/concord-hangar`.
- **Brine Extractor**: Pumps 12 BF/s through a pipe to the Harbour Command. Raiders go for the extractor itself. Tankers come with the infantry and collect salvage faster. Model `concord/structures/concord-extractor`.
- **Naval Yard**: Builds Skiff Lancers, Lamplighters and, at Tier 3, Prism Carriers. Ships within 25 m repair at 1% health per second. Model `concord/structures/concord-navalyard`.
- **Airfield**: Builds Kestrels. Three landing pads rearm one Kestrel each in 12 s. Model `concord/structures/concord-airfield`.
- **Radar Uplink**: Unlocks Tier 2 and the minimap. Extends prefab drop range by 80 m around itself and sees 120 m. Model `concord/structures/concord-radar`.
- **Research Spire**: Unlocks Tier 3 while you hold two vents. Model `concord/structures/concord-research`.
- **Sentinel Turret**: Twin lance turret. Offline without power. Model `concord/structures/concord-sentinel`.
- **Skyguard Battery**: Eight-cell missile battery. Offline without power. Model `concord/structures/concord-skyguard`.
- **Sea Wall Pylon**: Keeps a 45 m radius dry at every phase while powered. Unlocks the Sea Wall tide tool. Model `concord/structures/concord-seawall`.
- **Halo Array**: Orbital mirror superweapon. See Superweapons. Model `concord/structures/concord-halo`.

## Ironward Union: units

Ironward units are cheap for their health and hit hard up close, but they are slow, miss more often and have little anti-air before Tier 2.

| Unit | Tier | Cost | Build | Supply | Health | Armour | Speed | Sight | Built at |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Conscript Line** | 1 | 100 BF | 6 s | 1 | 80 x 4 | Infantry | 3.0 m/s | 65 m | Conscript Hall |
| **Stoker** | 1 | 300 BF | 10 s | 1 | 140 x 2 | Infantry | 2.8 m/s | 60 m | Conscript Hall |
| **Hauler** | 1 | 500 BF | 12 s | 1 | 1,100 | Heavy | 5.5 m/s | 45 m | Foundry |
| **Mule** | 1 | 600 BF | 14 s | 2 | 900 | Heavy | 8 m/s | 60 m | Foundry or Dry Dock |
| **Foundry Crawler** | 1 | 2,000 BF | 40 s | 3 | 3,000 | Heavy | 3.0 m/s | 60 m | Command Bastion or Foundry |
| **Bulwark** | 2 | 1,200 BF | 28 s | 3 | 1,500 | Heavy | 5.2 m/s | 65 m | Foundry |
| **Thunderhead** | 2 | 1,300 BF | 26 s | 2 | 750 | Light | 7 m/s | 60 m | Foundry |
| **Pike** | 2 | 1,100 BF | 25 s | 2 | 1,000 | Hull | 7.5 m/s | 70 m | Dry Dock |
| **Anvil** | 3 | 3,200 BF | 55 s | 6 | 6,500 | Heavy | 3.4 m/s | 85 m | Foundry |
| **Zeppelin Forge** | 3 | 3,000 BF | 60 s | 6 | 5,200 | Air | 4.5 m/s | 100 m | Zeppelin Mast |

| Unit | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Conscript Line | Bolt rifle | Bullet | 9 | 0.9 s | 40 m | — | 75% | ground | 10 vs Infantry |
| Stoker | Furnace flamer | Fire | 18 | 0.25 s | 18 m | 4 m | 100% | ground | 108 vs Infantry |
| Mule | Heavy machine gun | Bullet | 10 | 0.2 s | 40 m | — | 75% | ground, air | 50 vs Infantry |
| Bulwark | Twin 120 mm cannon | AP | 100 x 2 | 3.2 s | 50 m | 1 m | 80% | ground, ships | 62 vs Heavy |
| Thunderhead | 12-tube rocket rack | HE | 80 x 12 | 10 s | 40–160 m | 5 m | 60% | ground, ships, structures | 96 vs Infantry |
| Pike | Torpedoes | AP | 220 | 4 s | 65 m | — | 90% | ships | 55 vs Hull |
| Pike | Deck gun | AP | 45 | 1.5 s | 60 m | — | 80% | ground, ships | 30 vs Heavy |
| Anvil | Twin 203 mm turrets (3) | HE | 280 x 6 | 5 s | 85 m | 4 m | 75% | ground, ships, structures | 336 vs Infantry |
| Zeppelin Forge | Furnace bomb bay | HE | 250 x 4 | 6 s | 8 m below it | 8 m | 70% | ground, ships, structures | 167 vs Infantry |

### Conscript Line · Cheap infantry squad

- **Moves**: Foot; turns 360°/s. Swims when caught by the water.
- **Squad**: 4 soldiers. Cost and supply are per squad; health is per soldier.
- **Ability · Dig In (F)**: Fires 30% slower but takes 50% less Bullet, AP and HE damage. Cannot move. 3 s to dig in.
- **Reliability**: Medium. 75% hit chance on moving targets.
- **Crush**: Crushed by tracked and legged vehicles. **On death**: No wreck.
- **Requires**: Conscript Hall. **Model**: `ironward/units/conscript`
- **AI · targets**: Guard by default. Infantry, then Light vehicles. Stops to fire and advances in a loose line with 2 m between soldiers.
- **AI · movement**: Takes cover whenever it stops, like all infantry. Swims to shore when caught by the water.
- **AI · ability**: Dig In, autocast off: when on, it digs in after 3 s on Hold Position with enemies in sight.
- **AI · team**: Boards Mules on order and fires through their Fire Ports. Free lines from Reserve Call and Paradrop join the nearest group on Guard.

### Stoker · Flame trooper

- **Moves**: Foot; turns 360°/s. Cannot fire while swimming; the flamer is useless at Flood.
- **Squad**: 2 soldiers. Cost and supply are per squad; health is per soldier.
- **Ability · Smoke Pot (F)**: Throws a 12 m smoke cloud that blocks line of sight for 15 s. Cooldown 30 s.
- **Furnace flamer**: Leaves burning ground: 10 Fire DPS for 6 s.
- **Reliability**: Medium. Overheats after 6 s of continuous fire and vents for 3 s.
- **Crush**: Crushed by tracked and legged vehicles. **On death**: 25% chance the tank bursts: 60 Fire in 4 m.
- **Requires**: Conscript Hall. **Model**: `ironward/units/stoker`
- **AI · targets**: Aggressive by default. Infantry and garrisoned buildings, then Light vehicles. Closes to 15 m and sweeps the flame across groups. Holds fire while an ally is within 4 m of the aim point, and vents when no target is left rather than overheat mid-fight.
- **AI · movement**: Will not follow a target into water, because it cannot fire while swimming.
- **AI · ability**: Smoke Pot, autocast on: when it is advancing on a target more than 25 m away that is firing at it.
- **AI · team**: Its Fire burns the occupants of garrisoned buildings at 50%, so it is the first unit sent at garrisons.

### Hauler · Resource hauler

- **Moves**: Wheeled; turns 60°/s. Land only: swamped in shallow water, so it works the flats at Ebb.
- **Cargo**: 600 BF per trip.
- **Ability · Armoured Run (F)**: +30% speed for 5 s and crushes infantry it drives through. Cooldown 30 s.
- **Reliability**: High. Unarmed but armoured: the hardest hauler to kill.
- **Crush**: Crushes infantry during Armoured Run. **On death**: Wreck spills half its cargo as salvage.
- **Requires**: Foundry. **Model**: `ironward/units/hauler`
- **AI · targets**: Hold Fire by default. Unarmed. Runs the hauler loop between Extractor Bunkers or salvage fields and a drop-off.
- **AI · movement**: Land only: works the flats at Ebb and leaves them at the Rising siren with whatever it carries.
- **AI · ability**: Armoured Run, autocast on: drives through attacking infantry.
- **AI · team**: Flees to the nearest defence or army group and returns to work after 10 s without damage.

### Mule · Amphibious armoured transport

- **Moves**: Wheeled, amphibious; turns 80°/s, turret 120°/s. Swims at 6 m/s, so it can cross flooded flats with a squad inside.
- **Transport**: 6 infantry.
- **Ability · Fire Ports (F)**: Passengers fire from inside at 75% damage while the doors stay shut.
- **Heavy machine gun**: Also fires at aircraft: Ironward's only mobile anti-air.
- **Reliability**: Medium. 75% hit chance on moving targets.
- **Crush**: Crushes infantry. **On death**: Wreck, 90 BF salvage; passengers bail out with 50% health.
- **Country variant**: Steppe Combine builds the **Tachanka Mule** instead (see Factions and countries).
- **Requires**: Foundry or Dry Dock. **Model**: `ironward/units/mule`
- **AI · targets**: Guard by default. Infantry, then aircraft, then Light vehicles. Fires on the move at 15 points less hit chance. Loaded, it keeps 30 m back from enemy armour.
- **AI · movement**: Plans across water when the water route is shorter; it swims at 6 m/s.
- **AI · ability**: Fire Ports: a toggle, on by default. Passengers fire from inside at 75% damage.
- **AI · team**: Opens its doors only on an unload order, except that below 25% health it unloads on the nearest dry cell.

### Foundry Crawler · Construction vehicle

- **Moves**: Tracked; turns 30°/s. Land only. A half-built lowland structure keeps its progress through a Flood.
- **Ability · Anchor Plates (F)**: While assembling a structure it takes 50% less damage and cannot move.
- **Reliability**: High. Assembles one structure at a time in visible stages; the structure works only when finished.
- **Crush**: Crushes infantry, light vehicles, fences and walls. **On death**: Wreck, 300 BF salvage; the structure it was assembling stays half built.
- **Requires**: Command Bastion. **Model**: `ironward/units/foundry-crawler`
- **AI · targets**: Hold Fire by default. Unarmed. Drives to the build site and assembles the structure in stages.
- **AI · movement**: Tracked, land only. When a lowland structure cannot finish before Flood, the build button warns the player; the half-built structure keeps its progress.
- **AI · ability**: Anchor Plates: on automatically while it assembles.
- **AI · team**: If the site is under fire it waits 40 m away until it is quiet. It crushes enemy infantry, light vehicles and walls, never its own team's.

### Bulwark · Heavy tank

- **Moves**: Tracked; turns 45°/s, turret 60°/s. Strongest at Ebb, when Ironward units deal 10% more damage; swamped in shallow water.
- **Ability · Ram (F)**: Charges for 4 s at +80% speed, crushing light vehicles and walls; the first heavy target takes 300 AP. Cooldown 25 s.
- **Reliability**: Medium. 80% hit chance on moving targets.
- **Crush**: Crushes infantry, light vehicles, fences and walls. **On death**: Wreck, 180 BF salvage.
- **Country variant**: Grau Marches builds the **Rampart Bulwark** instead (see Factions and countries).
- **Requires**: Foundry, Tech Works. **Model**: `ironward/units/bulwark`
- **AI · targets**: Guard by default. Heavy, then ships, then structures. Fires on the move at 15 points less hit chance and closes to about 45 m.
- **AI · movement**: Avoids water. On Aggressive it drives through enemy infantry and fences to crush them.
- **AI · ability**: Ram, autocast off: when on, it rams the nearest Light vehicle or wall within 30 m, or a Heavy target below 300 HP.
- **AI · team**: Takes the front row in formations.

### Thunderhead · Rocket artillery

- **Moves**: Wheeled; turns 70°/s, turret 40°/s. Fires over water at ships, but swamped if caught in it.
- **Ability · Creeping Barrage (F)**: Walks 24 rockets along a drawn 40 m line over 8 s. Cooldown 45 s.
- **12-tube rocket rack**: Must be deployed (1.5 s) to fire; rockets scatter up to 6 m.
- **Reliability**: Low accuracy by design: 60% of rockets land within 2 m, the rest scatter up to 6 m.
- **Crush**: Crushed by tracked heavy units. **On death**: Rack cooks off: 120 HE in 6 m. Wreck, 195 BF salvage.
- **Requires**: Foundry, Tech Works. **Model**: `ironward/units/thunderhead`
- **AI · targets**: Guard by default. The point with the most enemy value within 5 m, between 40 and 160 m; structures when nothing else is in range. Deploys (1.5 s) as soon as a target is in range and fires full salvos. It undeploys and backs off when an enemy comes within 40 m.
- **AI · movement**: Keeps 60 m behind the front of its formation. Fires at anything allies see, well past its own 60 m sight.
- **AI · ability**: Creeping Barrage, autocast off: when on, it walks the barrage along the longest line of enemy defences in range.
- **AI · team**: Never fires where allies are within 10 m of the aim point, since its rockets scatter up to 6 m.

### Pike · Attack submarine

- **Moves**: Submarine, draft 2.6 m; turns 45°/s. Needs over 3 m of water to dive. At Ebb most of the map is closed to it.
- **Ability · Surface (F)**: Surfaces to use the deck gun on shore targets, or dives again. 3 s.
- **Torpedoes**: Only while submerged.
- **Deck gun**: Only while surfaced.
- **Reliability**: High. Invisible while submerged unless sonar, a flare or a listening post reveals it.
- **Crush**: Cannot be crushed. **On death**: Sinks; wreck becomes 165 BF of salvage at the next Ebb.
- **Requires**: Dry Dock, Tech Works. **Model**: `ironward/units/pike`
- **AI · targets**: Hold Fire by default. Ships, Hull first and largest first; surfaced, the nearest target ashore. Ambush: fires torpedoes at ships within 45 m (70% of its range), then moves 30 m away submerged while it reloads.
- **AI · movement**: Stays in water over 3 m deep, so at Ebb most of the map is closed to it. Adds 100% to path costs near known sonar.
- **AI · ability**: Surface: by order only. It never surfaces by itself.
- **AI · team**: Hidden and silent until it fires: torpedo hits reveal it for 3 s to the target's team.

### Anvil · Tracked land battleship

- **Moves**: Tracked, amphibious; turns 20°/s, turret 30°/s. Wades through shallow water but cannot enter deep water.
- **Ability · Stabilisers (F)**: Extends stabilisers and becomes a turret: fire rate doubled, cannot move. 3 s to deploy.
- **Twin 203 mm turrets (3)**: Three turrets of two guns; the rear turret covers the back arc.
- **Reliability**: Medium. 75% hit chance on moving targets; splash still lands on near misses.
- **Crush**: Crushes everything except other Tier 3 units. **On death**: Wreck, 480 BF salvage; blocks the tile until cleared.
- **Requires**: Foundry, Tech Works with Tier 3 charter. **Model**: `ironward/units/anvil`
- **AI · targets**: Guard by default. Each turret on its own: groups and structures first, then Heavy. Fires on the move at 15 points less hit chance and holds about 80 m from its targets. Its guns cannot fire within 10 m.
- **AI · movement**: Wades through shallow water but never enters deep water. Crushes everything except other Tier 3 units.
- **AI · ability**: Stabilisers, autocast off: when on, it deploys after an order to Hold Position with targets in range.
- **AI · team**: Has the highest steering priority: every other unit gives way to it.

### Zeppelin Forge · Airship factory

- **Moves**: Airship; turns 15°/s. Unaffected by the tide.
- **Ability · Paradrop (F)**: Drops a free Conscript Line onto the target point. Cooldown 30 s.
- **Furnace bomb bay**: Leaves burning ground: 20 Fire DPS for 8 s.
- **Reliability**: Medium. Slow and huge: every anti-air weapon on the map can reach it at 38 m.
- **Crush**: Cannot be crushed. **On death**: Falls in 6 s and explodes: 800 HE in 15 m below it.
- **Requires**: Zeppelin Mast, Tech Works with Tier 3 charter. **Model**: `ironward/units/zeppelin-forge`
- **AI · targets**: Guard by default. Whatever is below it: groups and structures first. Bombs whatever passes 8 m below it. On an attack order it flies over the target; on attack-move it steers over the densest enemy group on its route.
- **AI · movement**: Flies at 38 m and 4.5 m/s. Avoids known anti-air unless ordered.
- **AI · ability**: Paradrop, autocast on: drops a Conscript Line next to allies under attack within 60 m, or onto its attack target.
- **AI · team**: With auto-repair on, docks at its Zeppelin Mast below 30% health.

## Ironward Union: structures

Ironward structures are the toughest in the game and the slowest to build: a Foundry Crawler assembles each one on site.

| Structure | Tier | Cost | Build | Health | Armour | Power | Footprint | Requires | Role |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Command Bastion** | 1 | Start; 3,000 BF more | 80 s | 7,000 | Heavy | +20 | 30 x 30 m | — | Command structure |
| **Furnace Plant** | 1 | 600 BF | 20 s | 2,200 | Heavy | +60 | 16 x 12 m | Command Bastion | Power |
| **Conscript Hall** | 1 | 400 BF | 15 s | 2,400 | Heavy | -5 | 20 x 11 m | Command Bastion | Infantry production |
| **Foundry** | 1 | 1,600 BF | 35 s | 4,000 | Heavy | -15 | 28 x 22 m | Conscript Hall | Vehicle production |
| **Extractor Bunker** | 1 | 1,300 BF | 25 s | 3,200 | Heavy | -5 | 12 x 12 m | Command Bastion; a vent you hold | Resource extraction, garrison |
| **Dry Dock** | 1 | 1,500 BF | 30 s | 3,500 | Hull | -15 | 30 x 26 m, on water | Command Bastion | Ship production |
| **Zeppelin Mast** | 2 | 1,400 BF | 30 s | 2,600 | Heavy | -20 | 18 x 18 m | Tech Works | Aircraft production |
| **Tech Works** | 2 | 1,800 BF | 40 s | 3,200 | Heavy | -25 | 18 x 14 m | Foundry | Tier 2 and 3 tech |
| **Pillbox** | 1 | 700 BF | 18 s | 2,400 | Heavy | 0 | 9 x 7 m | Conscript Hall | Anti-armour defence |
| **Flak Tower** | 2 | 900 BF | 20 s | 2,000 | Heavy | -10 | 7 x 7 m | Tech Works | Anti-air defence |
| **Pump Works** | 3 | 2,000 BF | 40 s | 3,200 | Heavy | -40 | 14 x 12 m | Tech Works with Tier 3 charter; limit 1 | Tide control |
| **Quake Hammer** | 3 | 5,000 BF | 60 s | 6,000 | Heavy | -60 | 28 x 28 m | Tech Works with Tier 3 charter; limit 1 | Superweapon |

| Structure | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Command Bastion | Corner machine guns (4) | Bullet | 12 x 2 | 0.3 s | 50 m | — | 75% | ground | 80 vs Infantry |
| Pillbox | 88 mm gun | AP | 100 | 2.2 s | 60 m | 1 m | 80% | ground, ships | 46 vs Heavy |
| Flak Tower | Twin flak guns | Bullet | 28 x 2 | 0.4 s | 85 m | 3 m | 90% | air | 140 vs Air |

- **Command Bastion**: Builds Foundry Crawlers and holds the structure blueprints. Four corner towers carry machine guns; two cover each side. Model `ironward/structures/ironward-bastion`.
- **Furnace Plant**: Provides 60 power. Destroyed: the furnaces burst, 200 Fire within 10 m. Model `ironward/structures/ironward-furnace`.
- **Conscript Hall**: Builds Conscript Lines and Stokers. Three doors open for faster rallying. Model `ironward/structures/ironward-hall`.
- **Foundry**: Builds Haulers, Mules, Foundry Crawlers, Bulwarks, Thunderheads and, at Tier 3, Anvils. Vehicles within 25 m repair at 1% health per second. Model `ironward/structures/ironward-foundry`.
- **Extractor Bunker**: Pumps 12 BF/s into a 1,500 BF buffer that Haulers collect. Holds 4 infantry who fire from its ports. Model `ironward/structures/ironward-extractor`.
- **Dry Dock**: Builds Mules and Pikes. Ships within 25 m repair at 1% health per second. Model `ironward/structures/ironward-drydock`.
- **Zeppelin Mast**: Builds the Zeppelin Forge at Tier 3 and repairs a docked airship at 1% health per second. Model `ironward/structures/ironward-mast`.
- **Tech Works**: Unlocks Tier 2. The Tier 3 charter (1,500 BF, 45 s) unlocks Tier 3 while you hold two vents. Model `ironward/structures/ironward-techworks`.
- **Pillbox**: Needs no power. Holds 2 infantry who fire from its slit. Model `ironward/structures/ironward-pillbox`.
- **Flak Tower**: Twin flak guns. Overheat after 8 s of continuous fire and pause for 3 s. Model `ironward/structures/ironward-flak`.
- **Pump Works**: Keeps your lowland structures within 45 m online at Flood. Unlocks the Drain tide tool. Model `ironward/structures/ironward-pumpworks`.
- **Quake Hammer**: Seismic superweapon. See Superweapons. Model `ironward/structures/ironward-quakehammer`.

## Meridian Compact: units

Meridian units change shape and terrain: divers, transforming tanks, weather walkers and the strongest navy.

| Unit | Tier | Cost | Build | Supply | Health | Armour | Speed | Sight | Built at |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Reefhand** | 1 | 250 BF | 9 s | 1 | 110 x 3 | Infantry | 3.1 m/s | 65 m | Dojo Barge |
| **Tinker** | 1 | 500 BF | 12 s | 1 | 150 | Infantry | 3.0 m/s | 60 m | Dojo Barge |
| **Skimmer** | 1 | 500 BF | 12 s | 1 | 300 | Air | 26 m/s | 95 m | Shipwright |
| **Junk Builder** | 1 | 2,000 BF | 40 s | 3 | 2,400 | Hull | 5 m/s | 70 m | Harbour Palace or Shipwright |
| **Mantis** | 2 | 1,000 BF | 22 s | 2 | 1,000 | Light (tank) / Hull (boat) | 8 m/s land / 9.5 m/s water | 65 m | Shipwright |
| **Lantern** | 2 | 1,100 BF | 22 s | 2 | 600 | Air | 24 m/s | 90 m | Gyro Pad |
| **Tidecaller** | 2 | 1,200 BF | 24 s | 2 | 1,300 | Hull | 9 m/s | 80 m | Shipwright |
| **Leviathan** | 3 | 3,400 BF | 55 s | 6 | 7,000 | Hull | 5 m/s | 100 m | Shipwright |
| **Stormglass** | 3 | 2,600 BF | 45 s | 4 | 3,000 | Heavy | 4.5 m/s | 85 m | Shipwright |

| Unit | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Reefhand | Spear gun | AP | 30 | 1.4 s | 35 m | — | 80% | ground, ships | 21 vs Heavy |
| Skimmer | Nose gun | Bullet | 6 | 0.15 s | 40 m | — | 75% | ground, ships | 40 vs Infantry |
| Mantis | Twin 57 mm guns | AP | 55 x 2 | 1.8 s | 50 m | — | 85% | ground, ships | 61 vs Heavy |
| Lantern | Static pulse | Energy | 40 | 1 s | 35 m | — | 100% | air | 30 vs Air |
| Tidecaller | 40 mm deck gun | AP | 35 | 1 s | 55 m | — | 85% | ground, ships | 35 vs Heavy |
| Leviathan | Triple 305 mm turrets (3) | HE | 300 x 9 | 6 s | 110 m | 4 m | 75% | ground, ships, structures | 450 vs Infantry |
| Leviathan | Anti-air mounts (4) | Bullet | 10 x 2 | 0.3 s | 60 m | — | 80% | air | 67 vs Air |
| Stormglass | Lightning arc | Energy | 200 | 2.5 s | 60 m | — | 100% | ground, ships, air | 100 vs Heavy |

### Reefhand · Diver infantry

- **Moves**: Foot, amphibious; turns 360°/s. Swims at 3.6 m/s at full combat strength; the Flood is its best phase.
- **Squad**: 3 soldiers. Cost and supply are per squad; health is per soldier.
- **Ability · Submerge (F)**: Dives in any water: invisible while still, cannot fire. Surfacing takes 1 s.
- **Reliability**: High. 80% hit chance on moving targets.
- **Crush**: Crushed by tracked and legged vehicles on land. **On death**: No wreck.
- **Country variant**: Coral Sultanate builds the **Pearl Diver** instead (see Factions and countries).
- **Requires**: Dojo Barge. **Model**: `meridian/units/reefhand`
- **AI · targets**: Guard by default. Vehicles and ships, then infantry. Stops to fire. Submerged, it surfaces (1 s) only when a target is within 25 m.
- **AI · movement**: Prefers water routes and swims at 3.6 m/s; at Flood it crosses the lowland underwater.
- **AI · ability**: Submerge, autocast on: dives when idle in water, or when it takes fire it cannot answer.
- **AI · team**: Inside coral it stays hidden while moving slowly, so it waits there for armour to pass.

### Tinker · Engineer

- **Moves**: Foot; turns 360°/s. Swims when caught by the water; a bridge keeps the route open at Flood.
- **Ability · Floating Bridge (F)**: Lays a 12 m bridge section (600 HP) across shallow water. It rises and falls with the tide. Cooldown 45 s.
- **Reliability**: High. Captures neutral or damaged enemy buildings in 10 s, repairs structures and vehicles at 20 HP/s and clears mines. Tows 100 BF of salvage per trip.
- **Crush**: Crushed by tracked and legged vehicles. **On death**: No wreck.
- **Requires**: Dojo Barge. **Model**: `meridian/units/tinker`
- **AI · targets**: Guard by default. Unarmed. Repairs damaged allied structures and vehicles within 20 m. Captures only on order. Clears enemy mines it finds within 10 m.
- **AI · movement**: Stays 10 m behind combat units and avoids fire.
- **AI · ability**: Floating Bridge: by order only.
- **AI · team**: Repairs structures under attack first, then units below 50% health.

### Skimmer · Flying-boat scout

- **Moves**: Jet; turns 120°/s. Lands on any water tile, so its post moves inland with the Flood.
- **Ability · Listening Post (F)**: Lands on water and becomes invisible while still, with 50% more sight and sonar that reveals submerged units in 40 m. Armour becomes Hull.
- **Reliability**: Medium. 75% hit chance on moving targets.
- **Crush**: Cannot be crushed. **On death**: Crashes; no wreck.
- **Requires**: Shipwright. **Model**: `meridian/units/skimmer`
- **AI · targets**: Aggressive by default. Infantry and Light vehicles. Strafes: lines up, fires during a 2 s pass, then loops back at 40 m.
- **AI · movement**: Flies at 30 m and lands on any water tile.
- **AI · ability**: Listening Post, autocast on: lands and posts when ordered to Hold Position over water.
- **AI · team**: Its sonar contacts are shared with the whole team.

### Junk Builder · Construction barge

- **Moves**: Naval, draft 0.9 m; turns 25°/s. Shallow draft (0.9 m): sails into the lowland at Flood and can unfold there.
- **Ability · Raise Sails (F)**: +50% speed for 10 s; cannot unfold while sailing. Cooldown 40 s.
- **Reliability**: High. Unfolds in 15 s into a Harbour Palace annex: a second place that launches structure barges.
- **Crush**: Cannot be crushed. **On death**: Sinks; wreck becomes 300 BF of salvage at the next Ebb.
- **Requires**: Harbour Palace. **Model**: `meridian/units/junk-builder`
- **AI · targets**: Hold Fire by default. Unarmed. Sails to the annex site and unfolds there in 15 s.
- **AI · movement**: Draft 0.9 m: sails into the lowland at Flood, and avoids water that will drain below that before it arrives.
- **AI · ability**: Raise Sails, autocast on: when attacked while sailing.
- **AI · team**: Waits 40 m away from a site that is under fire.

### Mantis · Transforming tank and gunboat

- **Moves**: Wheeled, amphibious; turns 80°/s, turret 90°/s. Fights at full strength at every phase; switch forms as the waterline moves.
- **Ability · Change Form (F)**: Wheels on land, hull at sea. 2 s. In boat form it takes Hull damage instead of Light.
- **Reliability**: High. 85% hit chance on moving targets.
- **Crush**: Crushed by tracked heavy units in tank form. **On death**: Wreck, 150 BF salvage.
- **Requires**: Shipwright, Research Pagoda. **Model**: `meridian/units/mantis`
- **AI · targets**: Guard by default. Tank form: Heavy, then Light. Boat form: ships first. Fires on the move at 15 points less hit chance.
- **AI · movement**: Plans one route over land and water and adds 2 s for each change of form.
- **AI · ability**: Change Form, autocast on: switches at the waterline whenever its route crosses it.
- **AI · team**: In boat form it escorts ships; in tank form it joins armour formations.

### Lantern · Jammer gyrocopter

- **Moves**: Rotor; turns 150°/s. Unaffected by the tide.
- **Ability · Decoy Burst (F)**: Spawns three false radar contacts that fly for 20 s. Cooldown 40 s.
- **Static pulse**: Plus a jamming field: enemies within 35 m lose 40% accuracy and radar.
- **Reliability**: High. Its pulse never misses; its value is the jamming field.
- **Crush**: Cannot be crushed. **On death**: Crashes; no wreck.
- **Requires**: Gyro Pad. **Model**: `meridian/units/lantern`
- **AI · targets**: Guard by default. Aircraft only. Hovers over the centre of the group it guards, so its 35 m jamming field covers the front.
- **AI · movement**: Flies at 20 m. Ignores the tide.
- **AI · ability**: Decoy Burst, autocast on: when 2 or more missiles are locked on it or on an ally within 35 m.
- **AI · team**: Never leaves the group it guards to chase a target.

### Tidecaller · Mine-laying corvette

- **Moves**: Naval, draft 1.0 m; turns 50°/s, turret 90°/s. Mines drift landward on Rising and seaward on Falling.
- **Ability · Drifting Mines (F)**: Scatters 6 mines that drift with the tide current. Each deals 350 AP to the first ship it touches; they arm in 3 s and last 3 minutes. Cooldown 40 s.
- **Reliability**: High. 85% hit chance on moving targets.
- **Crush**: Cannot be crushed. **On death**: Sinks; wreck becomes 180 BF of salvage at the next Ebb.
- **Requires**: Shipwright, Research Pagoda. **Model**: `meridian/units/tidecaller`
- **AI · targets**: Guard by default. Ships, then targets ashore. Keeps 50 m from enemy ships and fires on the move at 15 points less hit chance.
- **AI · movement**: Lays mines up-current, ahead of the target's path by the distance the tide will carry them: landward on Rising, seaward on Falling.
- **AI · ability**: Drifting Mines, autocast on: when enemy ships are within 80 m on a route the current will carry the mines into.
- **AI · team**: Its mines never trigger on allies and are shown to its team, and friendly ships route around them.

### Leviathan · Battleship

- **Moves**: Naval, draft 2.0 m; turns 18°/s, turret 25°/s. Needs 2 m of water to sail. Beaching on purpose is safe; being stranded at Ebb is not.
- **Ability · Beach (F)**: Drives onto a shore or wading tile and becomes a fortress: 40% less damage, +25% range, repairs allies within 25 m at 2% health per second. 6 s to beach or refloat.
- **Triple 305 mm turrets (3)**: The rear turret covers the back arc.
- **Anti-air mounts (4)**: Four mounts; two face each side.
- **Reliability**: Medium. 75% hit chance on moving targets with the main guns.
- **Crush**: Cannot be crushed. **On death**: Sinks; wreck becomes 510 BF of salvage at the next Ebb.
- **Requires**: Shipwright, Research Pagoda with Tier 3 charter. **Model**: `meridian/units/leviathan`
- **AI · targets**: Guard by default. Main guns: structures and groups, then ships. Anti-air mounts: aircraft, each pair on its own side. Holds at about 100 m and fires full broadsides at targets over 2,000 HP. The rear turret covers the back arc. Its main guns cannot fire within 15 m.
- **AI · movement**: Needs 2 m of water. At the Falling warning it heads for deep water unless it was beached on purpose.
- **AI · ability**: Beach: by order only.
- **AI · team**: Beached, it repairs allies within 25 m. The computer beaches it next to its own ground forces at Flood.

### Stormglass · Weather walker

- **Moves**: Legged, amphibious; turns 45°/s. Walks through shallow water and along the seabed of deep water at half speed.
- **Ability · Local Squall (F)**: Grounds aircraft and halves vision within 50 m for 15 s. Cooldown 45 s.
- **Lightning arc**: Jumps to 2 more targets within 15 m for 70% and 49% damage.
- **Reliability**: High. The arc never misses.
- **Crush**: Crushes infantry. **On death**: The orb bursts: 300 Energy in 12 m. Wreck, 390 BF salvage.
- **Country variant**: Monsoon Republic unlocks it at Tier 2 (see Factions and countries).
- **Requires**: Shipwright, Research Pagoda with Tier 3 charter. **Model**: `meridian/units/stormglass`
- **AI · targets**: Guard by default. The enemy with the most other enemies within 15 m, aircraft included. Fires while walking. It cannot fire on the seabed of deep water.
- **AI · movement**: Walks through shallow water and along the seabed of deep water at half speed. Climbs cliff faces at half speed.
- **AI · ability**: Local Squall, autocast on: when 2 or more enemy aircraft are within 50 m.
- **AI · team**: Its arc never jumps to allies.

## Meridian Compact: structures

Every Meridian structure is a barge with Hull armour: fragile, but it can sail inland with the Flood and move away from danger.

| Structure | Tier | Cost | Build | Health | Armour | Power | Footprint | Requires | Role |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Harbour Palace** | 1 | Start; 3,000 BF more | 60 s | 4,200 | Hull | +20 | 20 x 30 m, on water | — | Command structure |
| **Tidal Generator** | 1 | 650 BF | 18 s | 1,600 | Hull | 30 / 50 / 70 | 12 x 18 m, on water | Harbour Palace | Power |
| **Dojo Barge** | 1 | 450 BF | 15 s | 1,600 | Hull | -5 | 14 x 20 m, on water | Harbour Palace | Infantry production |
| **Shipwright** | 1 | 1,700 BF | 30 s | 3,000 | Hull | -15 | 18 x 32 m, on water | Dojo Barge | Vehicle and ship production |
| **Extractor Barge** | 1 | 1,100 BF | 20 s | 1,400 | Hull | -5 | 10 x 14 m, on water | Harbour Palace; a vent you hold | Resource extraction |
| **Gyro Pad** | 2 | 1,400 BF | 28 s | 2,000 | Hull | -20 | 16 x 22 m, on water | Research Pagoda | Aircraft production |
| **Research Pagoda** | 2 | 1,900 BF | 40 s | 2,400 | Hull | -25 | 13 x 16 m, on water | Shipwright | Tier 2 and 3 tech |
| **Lighthouse Battery** | 1 | 800 BF | 18 s | 1,800 | Hull | -10 | 9 x 11 m, on water | Dojo Barge | Defence tower |
| **Coral Battery** | 2 | 900 BF | 18 s | 1,600 | Hull | -10 | 9 x 11 m, on water | Research Pagoda | Anti-air defence |
| **Maelstrom Engine** | 3 | 5,000 BF | 60 s | 4,000 | Hull | -60 | 26 x 30 m, on water | Research Pagoda with Tier 3 charter; limit 1 | Superweapon |

| Structure | Weapon | Type | Damage | Reload | Range | Splash | Hit chance | Targets | Best DPS |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Lighthouse Battery | Harbour gun | AP | 95 | 2 s | 75 m | — | 85% | ground, ships | 48 vs Heavy |
| Coral Battery | Coral missiles | AP | 60 x 6 | 5 s | 90 m | — | 95% | air | 72 vs Air |

- **Harbour Palace**: Launches every Meridian structure as a barge and builds Junk Builders. Can lift anchor and sail at 2.5 m/s. Model `meridian/structures/meridian-palace`.
- **Tidal Generator**: Power follows the tide: 30 at Ebb, 50 at Rising and Falling, 70 at Flood. The Surge Turbines upgrade (2,000 BF, Tier 3, one per player) unlocks the Spring Surge tide tool. Model `meridian/structures/meridian-tidal`.
- **Dojo Barge**: Builds Reefhands and Tinkers. Model `meridian/structures/meridian-dojo`.
- **Shipwright**: Builds Skimmers, Junk Builders, Mantises, Tidecallers and, at Tier 3, Leviathans and Stormglasses. Units within 25 m repair at 1% health per second. Model `meridian/structures/meridian-shipwright`.
- **Extractor Barge**: Anchors on a vent and streams 5 BF/s straight to your treasury, with no hauler to protect. Two barges can share one vent at 4 BF/s each. Model `meridian/structures/meridian-extractor`.
- **Gyro Pad**: Builds Lanterns and repairs a landed aircraft at 1% health per second. Model `meridian/structures/meridian-gyropad`.
- **Research Pagoda**: Unlocks Tier 2. The Tier 3 charter (1,500 BF, 45 s) unlocks Tier 3 while you hold two vents. Model `meridian/structures/meridian-pagoda`.
- **Lighthouse Battery**: Its beacon reveals 120 m and submerged units within 40 m. Model `meridian/structures/meridian-lighthouse`.
- **Coral Battery**: Six-tube launcher. Offline without power. Model `meridian/structures/meridian-coral`.
- **Maelstrom Engine**: Whirlpool superweapon. See Superweapons. Model `meridian/structures/meridian-maelstrom`.

## Neutral objects, bridges and props

Neutral objects belong to no faction: resources to capture, buildings to garrison, bridges to hold and props that give cover or explode. Every one has its own model under `environment/`.

| Object | Type | Health | Blocks | Cover | At the tide | In play |
| --- | --- | --- | --- | --- | --- | --- |
| **Brine-fire vent** | Resource node | Indestructible | No | None | Works at every phase; sea vents need a barge or an offshore extractor. | Capture by holding it with any unit for 6 s, uncontested; it counts towards the two vents Tier 3 needs. Build an extractor on it for 12 BF/s. |
| **Salvage field** | Resource, tide-exposed | Indestructible | No | None | Exposed only at Ebb; it floods at Rising and keeps what is left for the next Ebb. | Holds about 2,000 BF. A Tanker or Hauler collects 25 BF per second. Meridian Tinkers can tow 100 BF per trip. |
| **Tide Station** | Capturable building | 4,000 (repairs itself when neutral) | Yes | Heavy for infantry inside | On stilts: stays online at Flood. | Capture with a Tinker, or hold it for 20 s. Once per tide cycle the holder can delay or hasten the next phase by 20 s. Garrisons 4. |
| **Lighthouse** | Civilian landmark | 3,000 | Yes | Heavy for infantry inside | On a rock base; never floods. | Garrisons 6 infantry, who gain 50% more sight and range. |
| **Fishing hut** | Civilian building | 1,000 | Yes | Light for infantry inside | On stilts: stays dry at Flood. | Garrisons 3 infantry. |
| **Wooden pier** | Dock and walkway | 1,500 per 12 m section | Ships only | None | Deck sits above the Flood waterline. | Walkable at every phase; ships dock alongside to repair at 0.5% per second if your structure is within 40 m. Fire deals 150% to it. |
| **Pontoon bridge** | Bridge section | 1,200 per section | Ships | None | Floats: rises with the Flood and rests on the sand at Ebb. | Lets ground units cross water at every phase, but closes the channel to ships until a section is destroyed. Destroyed sections sink and can be rebuilt by a Tinker or Foundry Crawler for 300 BF. |
| **Channel buoy** | Navigation marker | 150 | No | None | Floats. | Marks deep channels. Reveals 40 m of water around it for its owner after capture by any ship. |
| **Shipwreck** | Landmark, tide-exposed | Indestructible | Yes on land; ships over 1.5 m draft at Flood | Heavy for infantry | Dry and walkable around at Ebb, a hidden hazard at Flood. | At Ebb its hold is a 1,000 BF salvage field. |
| **Tank wreck** | Battle debris | 800 | Yes | Heavy for infantry | Stays where it is; slows ships at Flood. | Collect for 180 BF salvage; clearing it frees the tile. |
| **Shell crater** | Battle debris | Indestructible | No | Light for infantry (25% less damage) | Fills with water at Flood. | Rough ground: wheeled units slow down. |
| **Sandbag wall** | Cover | 500 | Infantry and light vehicles | Heavy for infantry (50% less Bullet and AP) | Washed away if it is in the flats at Flood. | Crushed by tracked heavy units. |
| **Wire fence** | Obstacle | 100 | Infantry | None | Survives the Flood. | Any vehicle crushes it. |
| **Fuel drums** | Explosive prop | 50 | Infantry | None (dangerous) | Float away at Flood. | Explodes when destroyed: 250 HE within 8 m and burning ground for 6 s. |
| **Supply crates** | Pickup | Indestructible | No | None | Float and drift at Flood. | With supply crates on: the first unit to touch it gets one of 500 BF, a veterancy rank, or a full repair. |
| **Pine tree** | Vegetation | 200 | Infantry sight beyond 30 m | Light for infantry | High ground only. | Tracked and legged units knock it down. Fire burns it in 6 s. |
| **Scorched pine** | Vegetation, burnt | 80 | No | None | High ground only. | Decoration for burnt areas; any vehicle knocks it down. |
| **Palm tree** | Vegetation, islands | 150 | Infantry sight beyond 30 m | Light for infantry | Lowland; survives the Flood. | Tracked and legged units knock it down. |
| **Shrub** | Vegetation | 50 | No | Hides still infantry from more than 30 m | Lowland and high ground. | Any vehicle flattens it. |
| **Boulder** | Blocker | Indestructible | Everything on the ground | Heavy for infantry | A reef hazard at Flood. | Shapes chokepoints. |
| **Rock cluster** | Blocker | Indestructible | Everything on the ground | Heavy for infantry | A reef hazard at Flood. | Shapes chokepoints; legged units step over it at half speed. |
| **Coral cluster** | Seabed decoration | Indestructible | Ground units at Ebb | Light for divers | Exposed at Ebb, submerged at Flood. | Reefhands hidden in coral stay invisible even while moving slowly. |

## Terrain tiles and water

Terrain tiles are 48 m squares in one of three height bands, so the tide decides what each tile is at every moment. Speeds come from the terrain table under Movement, terrain and the tide.

| Tile | Height band | At Ebb | At Flood | Moves as | Cover | Buildable | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sand flats** | Seabed flats | Dry sand | Shallow water | Dry sand at Ebb; water at Flood | None | At Ebb, or at any tide on sea legs; Meridian barges | The main Ebb battlefield. |
| **Wet sand shore** | Flats to lowland | Wet sand | Wading, then shallow | Wet sand | None | Stilts or barges | Where amphibious units land. |
| **Grass plateau** | High ground | Dry | Dry | Grass | Light in trees | Yes, always online | Scarce and safe; Meridian barges cannot reach it. |
| **Rock cliff** | Lowland to high ground | Dry | Foot of the cliff floods | Cliff face: only legged units, at half speed | Heavy for infantry at the edge | No | Blocks all wheeled, tracked and hover units. |
| **Cliff ramp** | Lowland to high ground | Dry | Lower end floods | Packed earth | None | No | The only vehicle route up a cliff. |
| **Seabed basin** | Below the flats | Deep water | Deep water | Water at every phase | None | Naval structures, and others on sea legs that float | The only place submarines can stay submerged at Ebb. Every map with water starts gives each side one. |
| **Sandbar** | Seabed flats | Dry ridge | Shallow water | Dry sand at Ebb | None | No | A walkable bridge between islands at Ebb. |
| **Water surface** | All water tiles | Waterline low | Waterline high | Water | None | Naval structures only | A 48 m plane placed at the current waterline. |

Each tile ships as a mesh with baked textures, plus a 16-bit heightmap and a splat map for engine terrain systems.

## Balance sheet

*Chart: Computed from data/balance.csv in the asset pack · 24 armed units and defences · base stats, without veterancy, tide bonuses, abilities or splash*

Combat value per 1,000 BF = √(expected DPS × health) ÷ cost × 1,000.\
Expected DPS is after hit chance, against the armour class each unit hits hardest.\
Group median ±15%

Combat value multiplies expected damage by health and divides by cost, so twice the damage or twice the health at the same price scores 41% more. At equal cost the three main battle tanks are within 1% of each other; one against one the dearer tank wins (a Bulwark kills a Halberd in 24 s and needs 28 s to be killed). The score leaves out range, speed, splash, abilities and the tide, and those are what pay for each unit outside its band.

| Unit | Band | What pays for the gap | First lever if playtests disagree |
| --- | --- | --- | --- |
| **Reefhand** | Below | Anti-armour diver: 3.5 times a Warden squad's damage against Heavy armour, and it hides underwater. | Spear gun 30 → 34 damage. |
| **Mule** | Above | Heavy armour on a 600 BF transport that carries 6, and Ironward's only mobile anti-air. | Cost 600 → 700 BF (Tachanka Mule 650 → 750 BF). |
| **Thunderhead** | Below | Fires from up to 160 m, about three times a tank's range, with 5 m splash. It must deploy first. | Reload 10 → 9 s. |
| **Zeppelin Forge** | Below | A factory as much as a bomber: a free Conscript Line every 30 s, and an 800 HE crash when it falls. | Paradrop cooldown 30 → 25 s. |
| **Stormglass** | Below | The arc jumps to 2 more targets, up to 2.2 times the damage into a group; it also hits aircraft, and Local Squall grounds them. Monsoon Republic fields it at Tier 2, where its score sits inside the main battle band. | Arc 200 → 230 damage, then recheck Monsoon Republic. |
| **Sentinel Turret** | Above | Goes offline without power; the Pillbox needs none. | Twin lance 90 → 80 damage per bolt. |
| **Lighthouse Battery** | Below | A barge that can sail to a new spot. Its beacon reveals 120 m and submerged units within 40 m. | Harbour gun 95 → 105 damage. |
| **Flak Tower** | Above | Ironward's only dedicated anti-air, with 3 m splash against groups. | Flak 28 → 25 damage per shell. |

- **Left off the chart**: the Kestrel (its ammunition, 8 missiles or 2 bombs a sortie, limits it more than its reload), the Lantern (its value is the jamming field), the Aegis Walker (the shield bubble), the Tidecaller (the mines) and the Command Bastion. Unarmed units are not rated.
- **Tide bonuses** average about 3% over a full 8:00 cycle for every faction: Concord +8% through the 180 s of Rising and Falling (3.0%), Ironward +10% through the 150 s of Ebb (3.1%), Meridian +10% through the 150 s of Flood (3.1%).
- **Superweapons** all charge in 7:00, warn every player for 5 to 10 s and leave a command structure with at least 30% of its health. Each faction's mass-destruction doctrine card costs 24 charge and has a 240 s cooldown.
- **Countries** are budgeted at 7 points each (see Factions and countries). Retune a country whose win rate drifts more than 3 percentage points from its faction's average.
- **Retuning**: every number in this doc comes from `data/objects.json` in the asset pack, and `data/balance.csv` holds this sheet's inputs and scores. Change one number at a time, then run `tools/codex_render.py` to rewrite the data files and section text.
