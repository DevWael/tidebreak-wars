# Red Alert 3 research: Economy, bases, units and powers

Collected December 24, 2026 from the manual, guides, wikis, reviews and the released mod kit data. It explains how systems work and why they are fun. We take the lessons, not names, art, story, lines or exact unit copies, and none of its data files go into this project.

**Read [corrections.md](corrections.md) first.** A second check found mistakes in these reports, and it wins where they differ. [The roadmap](../roadmap.md) wins over both.

## 1. Economy: one resource node, one refinery, one collector

*Foundation. Confidence: High for income, cost and start money (three sources). Medium for mine size. Our 12 BF/s is a calculation, not a playtest.*

**How it works there**

CONFIRMED: ore sits in fixed mines on land and at sea. One collector works one mine: 250 credits per 10 s trip = 25/s = 1,500 a minute. A second collector on the same mine only queues. Skirmish starts with 10,000 credits. Refinery 2,000 (Empire 2,500), 20 s, -50 power, includes a free collector; it must stand next to the mine (green area shows the best spot). Extra collector 1,400 (Allies 1,000 since patch 1.05). CALCULATED: a refinery pays for itself in about 80 s; one tank factory running non-stop (1,000 credits per 10 s) needs four refineries. SINGLE SOURCE (wiki): a mine holds 30,000 to 100,000, so at least 20 minutes; an empty mine still gives 25 per trip. CONFIRMED: capturable oil derrick gives 500 at once, then 15 per 2 s (450 a minute); economy power +25% ore. Attached saboteur drone cuts a refinery by 28.6% (GameReplays test).

**Why it is fun**

More income only comes from more places on the map, so players must leave their base and there is always something fragile to raid. The wiki, citing a July 2008 developer interview, says mines were chosen because Tiberium Wars players just stacked refineries near their start field. The 80 s payback makes expanding always tempting and always risky.

**What players disliked**

Income too slow for big armies ('3 mines is not enough'), and the late game 'is a crawl due to depleted resources' (one Steam poster). A modder made an economy mod to raise all payouts. New Game Network's reviewer missed the old ore fields (search extract).

**What we had on that day**

Design: vent 40 BF/min plus extractor 6 BF/s = 400 BF/min (docs/object-reference.md:430; docs/game-design.md 'Income target'). Extractor 1,200 BF plus Tanker 600. Start 6,000 BF. Salvage fields about 2,000 BF at Ebb only. Code: none. A held vent earns match points, not money (src/Rules/Match.cs:98), and units arrive free every 30 s (Match.cs:11 and 107).

**What is missing**

Our design is about four times slower than RA3. One RA3 refinery pays for 1.5 tanks a minute, one of our vents for 0.36. An extractor with its Tanker pays back in 4.5 minutes instead of 80 s (3 minutes with a starting Tanker). RA3 players already found RA3 slow. At 1,200 BF/min from three vents, filling the 120-supply cap with Halberds (60 x 1,100 = 66,000 BF) would take 55 minutes.

**What to build**

Raise extractor output from 6 to 12 BF/s (Meridian 5 to 10) and keep 6,000 starting BF, so a vent gives 760 BF/min and an extractor pays back in 1:35, or 2:22 with its Tanker. I ran tools/pacing.py's model with this: Tier 2 at 2:35 to 4:38, Tier 3 at 4:46 to 8:04 (range covers 0% to 50% of income spent on army). Test 10, 12 and 15 with bots. Keep vents endless, so no late-game crawl. Give each extractor one free hauler, show '+500' over the drop-off, one hauler per extractor by default. Code: treasury per team in whole BF, extractor buffer, hauler loop as an order type.

**How to go beyond it**

Let the tide drive money, which RA3 cannot do: flats vents pay more but only land haulers reach them at Ebb and only floating ones at Flood; salvage opens every Ebb as a 90 s gold rush; a sunken ship becomes salvage at the next Ebb. The best raid time is then on the clock everyone sees.

**Needs first:** Buildings as objects in the simulation; Fog of war; Unit data loaded from data/*.csv instead of MoverData

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-strategy-guide-economy-guide
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-totw-harvester-crippling-and-repairs
- https://cnc.fandom.com/wiki/Ore
- https://cnc.fandom.com/wiki/Ore_refinery_(Red_Alert_3)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-beginners-guide
- https://steamcommunity.com/app/17480/discussions/0/2266942917238773905
- https://store.steampowered.com/manual/17480

## 2. Paying, build queues and sidebar tabs

*Foundation. Confidence: High for paying, tabs and dual queues. Medium for the nine-item limit. 'Two factories are not one faster factory' in RA3 is my reading, not a quoted source.*

**How it works there**

CONFIRMED (official manual): the price is taken bit by bit while the item is built. At zero credits the item pauses and resumes when money arrives. Seven tab keys sit on the right: production structures E, support structures R, infantry T, vehicles Y, aircraft U, navy I (six in the manual; the wiki counts the ship list as the seventh tab). Production buildings and support buildings (defences, superweapons) are two separate queues running at the same time; the data files call them MAIN_STRUCTURE and OTHER_STRUCTURE. Click the icon repeatedly to queue; a number shows the count; a shade sweeps as a clock; the icon flashes when ready. SINGLE SOURCE: at most nine items per tab. The Soviet crane (1,500 credits, 20 s, -50 power) adds a second building queue but cannot build another crane. Right-click with a factory selected sets the rally point. UNCERTAIN: a full refund on cancel is proven only for Soviet buildings (patch 1.11 reduced it by damage taken).

**Why it is fun**

Orders are given without leaving the fight. Paying as you go means you can always start something, never wait at a number. The clock sweep and the 'ready' flash give a small reward every few seconds.

**What players disliked**

Per-factory upgrades on the Empire side were called clumsy. Transforming aircraft and ground vehicles share one factory queue, which slows both.

**What we had on that day**

Design: a right sidebar with four tabs: structures, infantry, vehicles and ships, aircraft (docs/game-design.md 'UI and controls'). Payment method is not written down; tools/pacing.py assumes full price up front. Code: keys Z C E R T Y U I N only show 'That key is for base building' (game/Battle.cs:374).

**What is missing**

No queues, no payment rule, no second structure queue. Four tabs do not match RA3's six keys, which our controls promise to copy.

**What to build**

Six tabs on E R T Y U I. Two structure queues per command structure (production; defence and special). One queue per factory building; two factories build two units at once, not one faster. Pay per tick: each tick take cost x elapsed / total, using whole-number rounding that adds up to the exact cost; pause at zero. Left-click adds one, Shift-click five, right-click pauses then cancels with refund of what was paid. Commands go through Match.Give so replays keep working (Match.cs:48). Write this rule into the object reference and change pacing.py to match.

**How to go beyond it**

A 'ready at Ebb' hint on every icon: compare finish time plus travel time with the Tide Clock and show whether this unit arrives before the water. Add 'repeat until cancelled' for production, which removes busywork.

**Needs first:** Treasury; Buildings as objects; Sidebar interface

**Sources**

- https://store.steampowered.com/manual/17480
- https://cnc.fandom.com/wiki/Sidebar
- https://cnc.fandom.com/wiki/Crusher_crane
- https://github.com/LeeGeon-jin/RA3_v2.0
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11

## 3. Three ways to build a base

*Foundation. Confidence: High for the three methods. Core times are from the wiki and patch notes; exact costs changed between patches.*

**How it works there**

CONFIRMED: (a) Allies build inside the construction yard, then place the finished building almost at once anywhere in build range. (b) Soviets place first; the building grows on the spot, is exposed, and keeps building while its builder lives. (c) Empire builds a small core vehicle in about 4 s, drives it anywhere on the map with no range limit, then it unfolds. Core numbers (wiki): 400 health, speed 65 against 75 to 80 for tanks, amphibious, crushes infantry. Unfold times: dojo 8 s, generator 10 s, refinery and factory 16 s, tech 30 s, defence turret 15 s. Empire refinery costs 500 more. The slow drive is the real price.

**Why it is fun**

Each side has its own rhythm before a shot is fired. Placing is a surprise tool for Allies, a wall and a gamble for Soviets, a land grab for Empire. A producer interview summarised by a fan site says the Empire was meant to be deep, favouring unit control over base control, with the danger of spreading too thin.

**What players disliked**

Steam players called the Soviet method 'the worst among the 3, the enemy knows where and can attack it', and the Empire's 4 s cores 'borked' because three early refineries came too cheaply. Patches 1.08 and 1.11 kept adjusting these times.

**What we had on that day**

Design has three methods and they are good: Concord prefab airlift with 5 s of double damage on landing, Ironward crawler building in stages, Meridian barges at 3 m/s that anchor in 10 s and can move again (docs/object-reference.md:438-440). Code: none.

**What is missing**

Nothing is built. The Ironward start has one Foundry Crawler and no other builder, so losing it early (3,000 health, 2,000 BF, 40 s) stops everything.

**What to build**

Build Concord first (closest to a classic queue plus a delivery flight), Ironward second. One shared construction state machine: Queued, Paid part, Ready, In transit, Settling, Working, Offline. Ironward: stage 1 of 4 already blocks movement and has 25% health, health rises with progress; the Harbour or Bastion itself can also place structures within 40 m so one crawler loss is not a game over. Concord: shooting down a Skylift refunds 50% (already in the reference). Aim for equal time to income across factions: pacing.py shows Ironward reaching Tier 2 about a minute later than the others.

**How to go beyond it**

Meridian buildings that sail on the Flood are something RA3 never had. Let every faction see the footprint coloured by tide risk while placing: green always dry, amber floods (stilts +25%), red deep.

**Needs first:** Queues and payment; Placement rules; Building health and footprints in PathFinder

**Sources**

- https://store.steampowered.com/manual/17480
- https://cnc.fandom.com/wiki/Nanocore
- https://cnc.fandom.com/wiki/Allied_construction_yard_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Soviet_construction_yard_(Red_Alert_3)
- https://www.choicestgames.com/2008/07/ra3-in-depth-look-into-empire-of-rising.html
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.08

## 4. Build range, builders and expansion

*Foundation. Confidence: Medium: ranges come from modified data files; unpack times and costs from the wiki and patch notes. Our metres are my proposal.*

**How it works there**

Data-file values (from an unofficial mod based on EA's kit, so treat as single source): build range 600 around the Allied yard, 480 (600 on level ground) Soviet yard, 390 Allied hub, 240 around a factory, 270 airbase, about 180 around a refinery. For scale, a tank shoots 150. So a yard covers four tank ranges and each building extends the base a little. CONFIRMED: Allied collector (1,000) drives out and turns into a hub in 30 s; Soviet scout truck (1,200, 20 s) unpacks into an outpost in 5 s; Empire needs none. Construction vehicle: 5,000 credits, 60 s, 5,000 health, amphibious, can pack and unpack, and crushes light vehicles. Beta patch 1.6: Allies and Soviets cannot build at a different ground height than the building giving the range.

**Why it is fun**

The base becomes a front line that creeps to the next mine. A collector or truck driving out alone is a small story: will it arrive? Pros even drove construction vehicles over enemy tanks.

**What players disliked**

Using the construction vehicle as a battering ram and 'turret pushing' into enemy bases felt cheap to some. A complaint was that Allies expand too easily.

**What we had on that day**

Design: snap grid on land and shallow water; Concord in radar range, extended 80 m by a Radar Uplink; Ironward anywhere the crawler goes; Meridian anywhere on water (docs/object-reference.md:438-440 and 'Radar Uplink'). Vents are captured by holding 20 s (line 430); the code uses 6 s (src/Rules/Match.cs:10). Code: no placement.

**What is missing**

Concord's starting radar range is not a number anywhere. No rule stops turrets being dropped inside an enemy base. Capture time differs between design and code.

**What to build**

Write down: Harbour Command range 90 m, Radar Uplink +80 m, extractor 30 m (enough for two turrets), all other buildings 25 m. Defences may not be placed within 60 m of an enemy production building. Placement is legal only if the footprint is flat, unblocked, seen, and not in deep water. Keep 6 s capture for the first playable; 20 s made sense for a slow economy but is dull to watch. Let an expansion truck or barge be a visible unit for every faction.

**How to go beyond it**

Expansion windows: a flats vent can be claimed by armour at Ebb and must be held by hover or ships at Flood, so ownership changes on a rhythm instead of being settled at minute five.

**Needs first:** Building footprints; Fog of war

**Sources**

- https://github.com/LeeGeon-jin/RA3_v2.0
- https://cnc.fandom.com/wiki/Command_hub
- https://cnc.fandom.com/wiki/Sputnik
- https://cnc.fandom.com/wiki/Outpost_(Red_Alert_3)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-matiz-soviet-strategy-guide
- https://cnc.fandom.com/wiki/Red_Alert_3_beta_patch_1.6

## 5. Power

*Must. Confidence: High for rules, medium for the exact slowdown.*

**How it works there**

CONFIRMED (manual): too little power stops base defences and unit production 'slows to a crawl'. SINGLE SOURCE: build times about 1.5 times longer. Wiki numbers: power plant 800 credits, 10 s, +100; command yard +50; most production buildings and refineries -50; barracks -25; basic turret -25; advanced turret and superweapon -75. Soviet super reactor 2,000 credits, 30 s, +350 (500 before patch 1.11), unlocks Tier 2, and its explosion can wipe out what stands near it. Low power also stops superweapon charging. A spy cuts power for 30 s.

**Why it is fun**

One clear weak point to scout and strike. Killing three generators and rolling past dead turrets is a classic comeback or finishing move. The big reactor is a tempting bargain with a price.

**What players disliked**

New players lose defences without knowing why. No other strong complaint found.

**What we had on that day**

Design: capacity, not currency. Below zero: production at half speed, defences and radar off, Concord shields stop (docs/object-reference.md:433). Generators +50 to +60 for 600 to 700 BF; Fusion Plant explodes for 300 in 12 m. Lowland buildings without stilts go offline at Flood. Code: none.

**What is missing**

Rules are good and close to RA3. Missing: a warning before the flood takes generators offline, and which defences fail first.

**What to build**

Keep the numbers. Implement per team: capacity, use, and a flag Low. Recalculate only when a building starts, dies or goes offline. Show a two-colour bar beside the money and a spoken warning. Preview it: if the coming Flood will push power below use, turn the bar amber 30 s ahead and name the building. Let the player click turrets off to save power.

**How to go beyond it**

Make the tide part of power for all: Meridian already has generators giving 30, 50 or 70 by phase. A raid on a stilted plant at Flood then has a visible payoff in the clock.

**Needs first:** Buildings; Tide rule for building tiles

**Sources**

- https://store.steampowered.com/manual/17480
- https://steamcommunity.com/sharedfiles/filedetails/?id=168030674
- https://cnc.fandom.com/wiki/Super_reactor
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11
- https://cnc.fandom.com/wiki/Superweapon_(Red_Alert)

## 6. Selling, repairing, capturing, walls

*Must. Confidence: High except the general refund rate, which I could not confirm.*

**How it works there**

CONFIRMED: sell mode Z, repair mode C. Repair costs at most half the price from almost zero health, capped at about 90 credits a second per building, so dear buildings repair slower. Refinery sells for 500 (Allied; 300 before patch 1.05), Soviet 300, Empire 550. A deployed 1,000 hub sells for 500. No general percentage was found. Engineer: 500 credits, 10 s, 50 health, captures an enemy building in 3 s (added in patch 1.05; instant before that) or repairs one. Factories carry three repair drones, each 20 health a second. Walls: 10 credits a segment, 300 health, immune to rifles, crushed by heavy tanks. Players walled in collectors.

**Why it is fun**

Selling a building one second before it falls feels clever. An engineer slipping into a factory is a heist with huge stakes and simple counterplay.

**What players disliked**

Instant capture was hated enough to be patched. Selling exploits (free infantry from sold plants, sell-back tricks) needed several patches.

**What we had on that day**

Design: sell refunds 50%, wrecks leave 15% salvage, structures repair 2% a second for 15% of cost, vehicles 1% a second free near their factory (docs/object-reference.md:63-64). Only Meridian has an engineer (Tinker). No enemy-building capture for others. Sandbags and Rampart Line, no player-built walls. Code: units heal 2% a second at home (src/Rules/World.Combat.cs:155).

**What is missing**

Concord and Ironward have no engineer, so no capture or heist moments. No wall. Repair is far cheaper than in RA3 (15% against 50%).

**What to build**

Sell: 50% of price x remaining health share, takes 3 s, can be attacked while selling, no refund loopholes with captured buildings. Repair: 25% of price, 2% a second, only while money lasts. Add a one-man engineer to Concord and Ironward (500 BF, 10 s, 60 health, slow): captures in 5 s with a visible bar and an alarm for the owner, repairs a building 40% then is used up. Walls: 20 BF a segment, dragged as a line, built by all factions, crushed by heavy tanks.

**How to go beyond it**

Sea walls as real walls: a dearer segment (100 BF) that also holds water back up to wading depth for one zone. That turns walls from decoration into tide play.

**Needs first:** Buildings; Infantry units

**Sources**

- https://store.steampowered.com/manual/17480
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-totw-harvester-crippling-and-repairs
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.05
- https://cnc.fandom.com/wiki/Fortress_walls_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Allied_engineer_(Red_Alert_3)

## 7. Base defences

*Must. Confidence: High for the RA3 numbers. Range advice is comparison, not playtest.*

**How it works there**

Wiki numbers, damage confirmed in the data files. Tank gun range is 150. Basic turrets: 800 credits, 20 s, -25 power, range 300 (twice a tank): Allied multi-turret 1,000 health, changes weapon with the soldier inside; Soviet machine gun 625 health, 5 shots of 40, anti-infantry only; Soviet flak 2,000 health; Empire turret 1,000 health, switches between air and ground in 2 s. Advanced turrets, Tier 2 to 3: Allied beam 1,200 credits, 300 damage, +50% per linked tower up to +100%; Soviet coil 1,500, 450 damage, 900 when a trooper charges it, then works even without power; Empire 1,400, 350 damage; all range 350. Bunker for five soldiers, 500, built by an engineer. Weak spot: explosives do 150% to basic and 200% to advanced turrets.

**Why it is fun**

Turrets out-range tanks, so they buy time, but artillery (range 500) and power cuts break them. Crew and link tricks reward placing them well.

**What players disliked**

Players called the Soviet sentry gun 'awful' and the coil overpriced. Allied turret creep was feared.

**What we had on that day**

Five structures cover it: Sentinel 70 m, Skyguard 95 m, Pillbox 60 m with garrison and no power need, Flak 85 m, Lighthouse 75 m, Coral 90 m (docs/object-reference.md 'Structure AI'). Halberd 55 m, or 77 m locked down. Code: none.

**What is missing**

A locked-down Halberd out-ranges the Sentinel (77 against 70 m) at Tier 2 with no artillery needed, so defences are weak against Concord's basic tank. Concord and Meridian start with no anti-air or anti-infantry turret before Tier 2.

**What to build**

Sentinel range 80 m, Pillbox 65 m, Lighthouse 85 m. Give Concord and Meridian a light 500 BF Tier 1 turret that hits infantry and air weakly, the hole RA3 filled with multi-role turrets. Keep HE at 150% against buildings and add 200% against advanced defences if any are built. Turrets need sight; radar only shows contacts.

**How to go beyond it**

Tide-aware defence: a turret on stilts at the shoreline guards against tanks at Ebb and ships at Flood. Show both arcs while placing.

**Needs first:** Buildings; Power; Fog of war

**Sources**

- https://cnc.fandom.com/wiki/Multigunner_turret
- https://cnc.fandom.com/wiki/Sentry_gun_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Tesla_coil_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Spectrum_Tower
- https://cnc.fandom.com/wiki/Wave-force_tower
- https://steamcommunity.com/app/17480/discussions/0/2266942917238773905

## 8. Tech tiers, a different climb per faction

*Must. Confidence: High for structure and costs; timings are my calculation with one serial queue.*

**How it works there**

CONFIRMED (manual and wiki): Allies buy clearance at a yard or hub: 1,500 for Tier 2, 3,000 for Tier 3, and it only covers factories near that yard; each outpost pays again. Soviets build tech buildings: super reactor 2,000 and 30 s for Tier 2, lab 3,000 and 60 s for Tier 3, valid everywhere. Empire upgrades each factory separately, after a 2,500 tech core for Tier 3; one fully upgraded vehicle factory costs 5,000 in all and the upgrade is lost with it. Refinery comes before vehicle and ship factories everywhere. CALCULATED from costs and times: first Tier 2 tank possible at about 1:50 to 2:30.

**Why it is fun**

Tech is a bet the opponent can scout and punish. Each side has a different thing to kill: a yard upgrade, a volatile reactor, or a costly factory.

**What players disliked**

Empire's per-factory upgrades were widely felt to be fiddly. Fast Tier 3 needed several balance patches.

**What we had on that day**

Tier 2: Radar Uplink 1,000, Tech Works 1,800, Pagoda 1,900. Tier 3: Spire 2,500 or a 1,500 charter, and in both cases two held vents (docs/game-design.md 'Tech tiers'). pacing.py: Tier 2 at 3:10 to 6:25, Tier 3 at 6:50 to 13:13. Code: none.

**What is missing**

The two-vent rule is a better idea than RA3's. The climb is the same shape for all three sides, and much slower than RA3.

**What to build**

Keep vents as the Tier 3 key; if vents are lost, keep units and buildings but block new Tier 3 orders. Give each side a different risk: Concord's Radar Uplink also carries drop range, so losing it hurts twice; Ironward's Tech Works is tough but slow (keep 40 s); Meridian's Pagoda can sail away from danger. With the 12 BF/s economy, Tier 2 lands near 3:00 and Tier 3 near 6:00 to 8:00. Data: a 'requires' list per item, checked when queued and again each second.

**How to go beyond it**

Announce to everyone 'Ironward holds two vents: Tier 3 open', which creates a fight to stop it.

**Needs first:** Economy; Buildings; Vent ownership (exists in Match.cs)

**Sources**

- https://store.steampowered.com/manual/17480
- https://cnc.fandom.com/wiki/Heightened_Clearance
- https://cnc.fandom.com/wiki/Max_Clearance
- https://cnc.fandom.com/wiki/Allied_construction_yard_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Battle_lab_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Mecha_bay

## 9. Damage types, armour and how fast units die

*Foundation. Confidence: High for RA3 tables; duel times are calculations using reloads from modified data files.*

**How it works there**

About a dozen damage types against per-class armour (wiki): rifle does 50% to tanks, 25% to light harassers, 100% to buildings; tank cannon does 100% to tanks, 170% to light harassers, 10 to 20% to infantry, 150% to big ships; rockets 100% to tanks, 10 to 20% to infantry; autocannon 150% to infantry, 25% to tanks; explosives 250% to the heaviest tanks, 125% to buildings; electric 1,000% to infantry. Side hits 105%, rear 110%. Duel times CALCULATED from health, damage and reload: Allied tank (480 health, 60 damage each 1.0 s) kills its twin in about 8 s; Soviet tank (550, 35 each about 0.73 s) in about 11 s. A tank crosses its own gun range in about 2 s (speed 75 to 80, range 150).

**Why it is fun**

The right unit wins clearly and at a glance: tank shells bounce off infantry, machine guns shred it. Fights end quickly, so attention moves on. Wikipedia notes a rifleman can survive an anti-tank shell.

**What players disliked**

Some units 'lack any real counter' and massing wins (2009 rant, disputed by replies). One player disliked that units 'die much quicker' than in older games.

**What we had on that day**

Five damage types by five armour classes with a structure column (docs/object-reference.md 'Combat rules', data/damage_types.csv). Code: a 3x3 table per unit pair, not classes (src/Rules/Map.cs:17); damage in src/Rules/World.Combat.cs:77.

**What is missing**

Our table is smaller and easier to learn, good. But duels are twice as long: Halberd kills Halberd in 20 s and a Bulwark in 25 s, and a Halberd needs 8.5 s to cross its own range. AP does 100% to light, heavy, hull and air, so tank guns have no weak side except infantry.

**What to build**

Move to real armour classes now: Damage[type][armour] loaded from data. Set AP to Light 125, Heavy 100, Hull 100, Air 100, Infantry 20. Bring main tank duels to 11 to 13 s by raising damage 60%, not cutting health, and test with bots. Give light raiders a clear predator. Skip side and rear armour; players cannot see it. Add a one-line 'Good against / Weak against' to every unit card.

**How to go beyond it**

Let water be armour: a unit in wading depth could take 15% less HE and 15% more Energy. One simple rule players can see, unique to us.

**Needs first:** Unit data from CSV files

**Sources**

- https://cnc.fandom.com/wiki/Guardian_tank
- https://cnc.fandom.com/wiki/Hammer_tank
- https://cnc.fandom.com/wiki/Peacekeeper
- https://cnc.fandom.com/wiki/Riptide_ACV
- https://github.com/LeeGeon-jin/RA3_v2.0
- https://www.gamereplays.org/community/index.php?showtopic=515977

## 10. Unit classes, costs and build times

*Foundation. Confidence: High for numbers; roster advice is judgement.*

**How it works there**

Typical values (wiki, final patch), cost / build time / health. Tier 1: basic rifle 100 to 200 / 4 to 5 s / 100 to 160; anti-tank or anti-air infantry 300 to 400 / 5 s / 100; scout animal or drone 200 to 300 / 2 to 5 s; engineer 500 / 10 s / 50; anti-infantry vehicle 750 to 900 / 10 s / 350 to 500; transport 500 to 900 / 5 to 10 s, carries 5; scout-boat class 750 to 900 / 10 s / 300 to 400. Tier 2: main tank 950 to 1,000 / 10 s / 380 to 550; cruiser or submarine 1,500 to 1,800 / 18 to 20 s / 1,200 to 1,250; infiltrator 1,000. Tier 3: super-heavy 2,000 / 20 s / 3,000; artillery 1,200 to 1,800 / 15 to 20 s / 400 to 500, range 200 to 500; siege ship 2,000 to 2,200 / 22 to 30 s / 1,500, range 750 to 1,000; heavy bomber 2,000 to 2,500. Rule of thumb: about 1 s per 100 credits. Each faction has 15 to 18 combat units. Unit cap: 50 on console (one forum post); no PC figure found.

**Why it is fun**

Every tier opens a new job, not just bigger numbers. Cheap scouts at 2 s get players moving in the first half minute. Amphibious units let a land army become a sea raid.

**What players disliked**

Bullfrog and sickle-type units felt overpriced; one versatile Empire flyer was used 'in every match'; Vindicator plus infantry spam dominated for months.

**What we had on that day**

29 units in three factions with one job each (data/units.csv). Halberd 1,100 / 25 s / 1,200; Bulwark 1,200 / 28 s / 1,500; Warden squad 200 / 8 s. Code: three units, hard-coded (src/Rules/Map.cs:6-23), World capacity 500 and dead units are never reused (src/Rules/World.cs:102, Match.cs:38).

**What is missing**

Build times are about 2.5 times longer per BF than RA3 for tanks. No Concord anti-tank or anti-air infantry, so no early answer to aircraft or tanks from the barracks. No Concord artillery. A long match with real production would fill the 500 slots and silently stop making units.

**What to build**

Build times near 1 s per 70 BF: Halberd 16 s, Bulwark 17 s, Skiff 10 s, Warden 4 s, Tier 3 at 30 to 35 s. Add two missing roles before stage 3: a rocket squad for Concord (300 BF, 6 s, AP, ground 50 m, air 75 m) and an anti-air option for Ironward Tier 1. Keep the 120 supply cap. In code, turn Mover into an index into loaded unit data and reuse dead slots with a generation number.

**How to go beyond it**

Every unit card shows two small icons, best and worst tide phase. Half our roster can change job with the water; make that the thing players talk about.

**Needs first:** Unit data from CSV files; Slot reuse in World

**Sources**

- https://cnc.fandom.com/wiki/List_of_Red_Alert_3_units
- https://cnc.fandom.com/wiki/Conscript_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Apocalypse_tank_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Assault_destroyer
- https://cnc.fandom.com/wiki/Athena_cannon
- https://gamefaqs.gamespot.com/boards/944932-command-and-conquer-red-alert-3/48019954
- https://www.gamereplays.org/community/index.php?showtopic=437869

## 11. Aircraft, airfields and reload trips

*Must. Confidence: High; reload and ammo values appear in the wiki, patch notes and data files.*

**How it works there**

CONFIRMED: Allied airbase 1,000 credits, 15 s, needs only a power plant, so bombers can fly before a minute is up (CALCULATED about 0:40). Four planes per airbase (the patch 1.05 notes fixed an exploit that allowed more). Bomber 1,200, 15 s, 350 health, two bombs of 120, then flies home; reload 10 s (was 5 s before patch 1.08), 7 s with the upgrade, which adds a third bomb. Return-home button gives +25% speed (was +50%). Fighter 1,000, 90 rounds, 10 s reload, about half damage against other fighters. Helicopters, the giant airship (2,500 credits, 6,000 health, speed 30) and Empire transformers never need to land. Docked planes take double damage from cannons and rifles. Bombers do only 28% to collectors. Three repair drones per base heal 20 a second.

**Why it is fun**

A sortie is a short round trip with a decision: one more pass or go home? The base is the leash and the target. Harassing from 0:40 makes the opening lively.

**What players disliked**

Vindicator rush was the biggest balance complaint; EA doubled reload time, cut ammo and collector damage.

**What we had on that day**

Kestrel: 1,400 BF, Tier 2, 8 missiles or 2 bombs of 450, 12 s rearm on one of three pads (docs/object-reference.md:658-671). Ironward's first aircraft is a Tier 3 airship. Code: no air layer.

**What is missing**

No aircraft in code: needs height, no pathfinding, ammo and pads. Air starts at Tier 2 for Concord, which is safer than RA3.

**What to build**

Keep Tier 2. Make supply a link: an aircraft needs its own pad to be built, limit three per field. States: Parked, Outbound, Attack run, Return, Rearm. Space or a button sends them home, +25% speed. Bombs do 40% to haulers. Parked aircraft take 200% from ground guns. Each base gets anti-air by the time Tier 2 is reachable. Bombs of 450 x 2 kill any extractor in two sorties: check this in bot matches.

**How to go beyond it**

A carrier that sails in on the Flood is a forward airfield for 90 seconds. Let Kestrels rearm on any friendly carrier or yard deck.

**Needs first:** Fog of war; Buildings; Anti-air weapons

**Sources**

- https://cnc.fandom.com/wiki/Vindicator
- https://cnc.fandom.com/wiki/Airbase
- https://cnc.fandom.com/wiki/Apollo_fighter
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.08
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.05
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-advanced-all-in-strategy-guide

## 12. Crushing, transports and garrisons

*Should. Confidence: High for crush numbers (wiki, with the construction vehicle's also in the data files). Our values are a proposal.*

**How it works there**

Crushing uses two numbers per unit; a crusher flattens anything whose resistance is not higher (wiki): infantry 10, heavy infantry 20, most vehicles 20, commandos 50, super-heavies 30, construction vehicle resists 31. Tanks crush at 20, super-heavies and construction vehicles at 30. G is crush-move. A burrowed tank-hunter resists 30. CONFIRMED: transports carry 5, are amphibious, speed 90 to 100; passengers die with the Allied one; the Soviet one fires them out of a cannon; the Allied car changes weapon with one passenger. Garrisoned infantry in civilian buildings get +75% range (100% before patch 1.11), leave when the building is badly damaged, and some units clear garrisons.

**Why it is fun**

Driving over a squad is instant, physical and funny, and dodging with scatter (X) is a skill both sides see. Garrisons turn cheap infantry into map control.

**What players disliked**

Construction vehicles used to crush tanks. Garrisons near start mines decided some maps.

**What we had on that day**

Crush text per unit, Bulwark ram, Mule for 6 with fire ports, garrison sizes for Pillbox, Bunker, lighthouse, hut (docs/object-reference.md:209-213, 393, 398). Code: no infantry, units only push apart.

**What is missing**

No crush order (G in the reference means Guard, G in RA3 means crush), and no number system. No bonus for garrisoned range outside the lighthouse.

**What to build**

Give each unit Crusher and Resist 0 to 3: infantry resist 1, light vehicles 2, heavy tanks and haulers 3, Tier 3 units 4. Crushes when Crusher >= Resist, contact, enemy, moving over 2 m/s. Medium tanks crusher 1, Bulwark 2 (3 while ramming), Anvil 3. Infantry on Guard step aside once every 5 s if they see it coming. Bind crush-move to G. Garrison: +25% range, 75% less damage, evicted below 20% building health. Transports: boarding 1 s, passengers survive at 50% health on land and are lost in deep water.

**How to go beyond it**

Load infantry before Rising, unload behind the enemy at Flood: put a 'boards by tide' warning on transports. Swimming infantry in the flats are crushable by ships.

**Needs first:** Infantry units; Contact detection between enemies in World.Movement.cs

**Sources**

- https://cnc.fandom.com/wiki/Tankbuster
- https://cnc.fandom.com/wiki/King_Oni
- https://cnc.fandom.com/wiki/Bullfrog
- https://cnc.fandom.com/wiki/Multigunner_IFV
- https://cnc.fandom.com/wiki/Garrisoning
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11
- https://store.steampowered.com/manual/17480

## 13. One secondary ability on every unit (F)

*Must. Confidence: High.*

**How it works there**

CONFIRMED: nearly every unit has exactly one, all on F, in three kinds: instant, switch of mode, or aimed. Cooldowns (data files and wiki): mode switches 1 to 2 s, transforming between air and ground 15 s, jumps 10 to 20 s, stun bark 60 s, big ship weapons 30 to 60 s. Examples of the pattern: more armour but no gun; a laser that makes the target take more damage; draining health at double range while standing still; a shield for artillery that takes 2,000 damage; heavy charge of 500 damage every 60 s. Most are free; bribery costs money.

**Why it is fun**

One key makes every unit a small puzzle, and abilities are choices with a cost, not free bonuses. Timed well they flip a fight: a Substack reviewer says a bad match-up can become a surprise win.

**What players disliked**

Needs a lot more hands-on control than older games. Some said too many abilities. VideoGamer felt that against the computer you can win while ignoring them (search extract).

**What we had on that day**

Same idea in the design, with autocast per unit. Code: lock down for the tank (+40% range, 2 s switch) and boost for the hovercraft (+60% for 4 s, 20 s cooldown); the ship has none (src/Rules/World.Orders.cs:81-101, World.Combat.cs:12).

**What is missing**

The ship's flare is missing. Autocast is off by default for most, so new players get nothing out of the system.

**What to build**

Three ability kinds in data: Instant, Toggle, Aimed, with cooldown, duration and effect list. Two or more toggles at most per army type. With mixed groups F fires for all ready units; aimed ones take the click in turn, nearest first, one unit per click. Turn autocast on for simple ones (dig in, boost out of danger) and off for costly ones. Show cooldown as a ring on the portrait and a small dot over the unit. Add the flare before the next playtest.

**How to go beyond it**

Tie one ability per faction to the phase change (example: ship leaves an anchored mine line as water falls). Players then learn abilities through the clock, not a list.

**Needs first:** Status effects system (slow, blind, shield, stunned)

**Sources**

- https://store.steampowered.com/manual/17480
- https://cnc.fandom.com/wiki/Special_ability_(Red_Alert_3)
- https://github.com/LeeGeon-jin/RA3_v2.0
- https://infinitelives.substack.com/p/red-alert-3-makes-a-strong-case-for
- https://steamcommunity.com/app/24790/discussions/0/3199243752762384059

## 14. Veterancy

*Should. Confidence: Medium: percentages from the wiki only.*

**How it works there**

Wiki: each kill gives experience equal to the victim's price; ranks at 3, 6 and 9 times your own price. Veteran +25% damage; Elite +25% health; Heroic +25% range and sight, +20% speed, self-heal 2 a second (infantry) or 6 (vehicles), immunity to stun and bribery, new shot effects. Killing a ranked unit gives 2, 3 or 4 times the experience. Factories are worth 4,500, construction yards 10,000. A high threat level adds +50% or +100% speed. Each captured academy raises all new units by one rank. The manual describes the ranks more loosely, so take the percentages as single source.

**Why it is fun**

Each rank feels different: hits harder, lives longer, reaches further. Players start naming and saving units. Killing an enemy hero unit is a prize.

**What players disliked**

No strong complaint found.

**What we had on that day**

Ranks at 1, 2 and 4 times own cost; up to +50% damage, +30% health, +20% fire rate, self-heal 1% a second (docs/object-reference.md:66-73). Code: none.

**What is missing**

Our ranks come three times faster and grow the same stats each time, up to about 1.8 times damage output. That can snowball.

**What to build**

Ranks at 2, 4 and 7 times own cost. Rank 1 +20% damage, rank 2 +20% health, rank 3 +15% range, +15% speed, self-heal and a gold shot trail. Kills of ranked units count 1.5, 2 and 3 times. Support units earn half of what they help with, which RA3 lacked for some support aircraft. Store experience as a whole number per unit; add it to Fingerprint().

**How to go beyond it**

Let a unit that survives a full tide cycle in battle earn a small 'tide-hardened' badge with +10% speed in wading water. A story, with little balance risk.

**Needs first:** Unit prices in the rules

**Sources**

- https://cnc.fandom.com/wiki/Veterancy
- https://cnc.fandom.com/wiki/Veteran_Academy
- https://store.steampowered.com/manual/17480

## 15. Commander powers: points, trees, cooldowns

*Must. Confidence: High for structure and cooldowns (wiki and data files; the top bomb is 300 s in one and 360 s in the other). Medium for threat numbers.*

**How it works there**

CONFIRMED: points come slowly during battle and are spent in the match in three columns. Each column has an upgrade, a second power, then a third with three levels: 15 purchases per faction (counted), one point each, lower before higher. Uses are free, with cooldowns: most 120 s; three-level strikes 120, 240, 300 to 360 s; toxin raid and orbital drop 180 s. Strikes warn with a flare and siren 3 to 20 s ahead. Examples: +25% income, -25% prices, -25% build time, +25% aircraft health and +50% ammo, reveal a strip, freeze, lift vehicles away, a bomb of 750 to 1,500 damage with a 5 to 20 s fuse. Threat meter (wiki): you gain 75% of the price of what you kill and 300% of the price of what you lose; from 12,500 points you earn powers 50% faster, from 37,500 twice as fast; it drains 50 to 300 a second. You need a living construction yard. NOT FOUND: minute of the first point.

**Why it is fun**

Bloody battles, won or lost, bring new toys sooner, and the losing side gets the most. Choosing during the match answers what the enemy does. Powers combine, such as lifting tanks and then dropping them on a base.

**What players disliked**

'Most support ability power are too damn OP', satellite spam, and the Easy computer dropping powers constantly. Warnings and fuses were lengthened in patches.

**What we had on that day**

Design: pick 3 of 9 cards before the match; charge 1 per 100 BF destroyed and 1 per vent per minute; costs 4 to 24, cooldown 60 to 300 s, one slot per tier (docs/object-reference.md:448, data/doctrine_cards.csv). Code: none.

**What is missing**

All choice happens in the lobby, so nothing adapts to the enemy and new players choose blind. Charge rewards only the winner: no comeback.

**What to build**

Choose in the match: when a tier opens, show that tier's 3 cards, pick one. Add charge for losses: 1 per 60 BF lost, next to 1 per 100 BF destroyed, but cap loss charge at 6 a minute so nobody feeds units. Keep warnings of 5 s or more, shown on map and minimap for all. No permanent economy card in the first version; RA3's income cards were nearly always taken. The computer uses at most one card per 90 s on Easy.

**How to go beyond it**

Cards that care about the phase: the same card is stronger in one phase (Steam Smoke lasts longer in Rising). Show the bonus on the card so the clock becomes part of the hand.

**Needs first:** Unit prices; Fog of war for targeting rules; Status effects

**Sources**

- https://store.steampowered.com/manual/17480
- https://cnc.fandom.com/wiki/Top_Secret_Protocol
- https://cnc.fandom.com/wiki/Threat_Meter
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-strategy-guide-secret-protocol-guide-allies
- https://github.com/LeeGeon-jin/RA3_v2.0
- https://steamcommunity.com/app/24800/discussions/0/1627412171725341098

## 16. Superweapons and ultimate weapons

*Later. Confidence: High: 180 and 360 s in wiki and data files, price cut in the patch notes.*

**How it works there**

CONFIRMED: two kinds per faction. Support: teleport units, make units invulnerable for about 25 s, or a 30 s closed wall; 180 s charge. Ultimate: 360 s charge. Both have a public timer, are announced and revealed when built, cannot charge with low power, build limit 1 (stated for one), -75 power, 30 s build. Prices were halved in the last big patch: 3,000 to 1,500 and 5,000 to 2,500. Allied ultimate alone takes about half a construction yard's health (wiki); extra units in the zone make it worse. Manual tip: an ultimate does not guarantee victory. Producer comment in an interview: 'another layer of nuance' in online play (search extract).

**Why it is fun**

A visible countdown makes the whole map act now. The support kind enables clever plays (move an army, save a base) and is more interesting than plain destruction.

**What players disliked**

Computer players put money into superweapons too early and went broke. Late games became races.

**What we had on that day**

One 5,000 BF weapon per faction, 60 power, 7:00 charge, warning 5 to 10 s, never kills a full-health command structure (docs/object-reference.md:512-516). First strike at 19:34 to 30:51 by pacing.py, for matches meant to last 15 to 25 minutes. Code: none.

**What is missing**

Most matches would end before the first strike. EA itself halved prices because they were too rare online. We have no support kind; tide tools partly fill that.

**What to build**

3,500 BF, 60 s build, 5:00 first charge, 6:00 after each strike. With 12 BF/s vents the first strike lands at about 13 to 19 minutes (calculated with 5,000 BF, so a bit earlier at 3,500). Treat tide tools as our support kind: own building 1,500 BF, once per cycle. Reveal the building and show a timer on all screens. Build this in stage 4, not before.

**How to go beyond it**

Link the strike to the clock: the whirlpool needs water, so its owner wants Flood; the quake is strongest on wet sand in Falling. Everyone can then predict the likely minute, which is more tense than a random timer.

**Needs first:** Power; Tier 3; Buildings; Warning markers on map

**Sources**

- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11
- https://cnc.fandom.com/wiki/Superweapon_(Red_Alert)
- https://cnc.fandom.com/wiki/Vacuum_imploder
- https://cnc.fandom.com/wiki/Proton_collider
- https://github.com/LeeGeon-jin/RA3_v2.0
- https://store.steampowered.com/manual/17480

## 17. Commandos

*Later. Confidence: Medium: stats from the wiki only.*

**How it works there**

Wiki: one per player, Tier 3, 2,000 credits, 30 s, 300 to 350 health, swims, sight 325, normal tanks cannot crush them (resists 50), half damage from explosives, only 12% from snipers (Soviet). Each has one signature: explosives on buildings and vehicles plus a jump 5 s back in time; a rifle at range 300 that marks buildings for an air strike and shoots drivers so vehicles stand empty; a mind power that kills any unit in about 3 s, one at a time.

**Why it is fun**

One precious unit with its own voice and rules, able to turn a battle if guarded or to be lost in a second. Good for campaign missions.

**What players disliked**

The mental-power commando was often called overpowered online (my memory, not checked). No source found for others.

**What we had on that day**

None. The roster has no hero unit (data/units.csv).

**What is missing**

No single unit players remember by name, which also weakens the campaign and voice plans.

**What to build**

Add one per faction after stage 4: 2,000 BF, 30 s, limit 1, supply 3, 300 health, swims, cannot be crushed by medium tanks. New ideas, not copies: Concord harbour pilot who takes over an empty or damaged ship; Ironward foreman who overloads a machine or building so it explodes after 6 s; Meridian tide reader who walks on the seabed and can hold one 15 m circle dry or wet for 10 s.

**How to go beyond it**

A hero who uses the tide itself is something no other game has. Use in campaign missions before multiplayer.

**Needs first:** Infantry; Abilities; Detection and stealth

**Sources**

- https://cnc.fandom.com/wiki/Tanya_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Natasha_Volkova
- https://cnc.fandom.com/wiki/Yuriko_Omega

## 18. Neutral buildings to fight over

*Should. Confidence: High for derricks; medium for the others.*

**How it works there**

Engineers capture neutral structures: oil derrick 500 at once and 450 a minute, 1,500 health, explodes when destroyed since patch 1.11; observation post reveals the map around it, 10,000 health; academy gives every new unit one rank, stacking to three; also repair and healing buildings. Crates give money, health or rank. Some derricks stand in water. Empire guides send the first two barracks cores straight to derricks.

**Why it is fun**

Gives the first two minutes a target away from home and starts small fights early.

**What players disliked**

No strong complaint found beyond start-position luck on some maps.

**What we had on that day**

Vents, Tide Station, lighthouse, hut, crates, bridges, salvage (docs/object-reference.md:1137 onward). Code: three vents with capture by presence (src/Rules/Match.cs:74-105).

**What is missing**

The variety is there on paper. Tide Station (move the phase by 20 s) is stronger than anything in RA3 but unproven.

**What to build**

First playable map: 6 vents, 1 lighthouse, 1 derelict workshop (repairs vehicles within 20 m), no Tide Station until people understand the tide. Capture by presence for all of them, with the same ring as vents. Put the first contested object about 25 s of driving from both bases.

**How to go beyond it**

Objects that exist only in one phase: the wreck with 1,000 BF at Ebb, a drifting supply raft at Flood.

**Needs first:** Economy; Buildings

**Sources**

- https://cnc.fandom.com/wiki/Oil_derrick_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Veteran_Academy
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=loony-evs-cabana-guide

## 19. Match pacing minute by minute

*Foundation. Confidence: Medium: timings are my simulation, match length is weakly sourced.*

**How it works there**

CALCULATED with official costs, 10,000 start and one queue (no army, no losses). Soviet opening power, barracks, 2 refineries, power, refinery, super reactor, factory: refineries done 0:40, 1:00, 1:30; Tier 2 at 2:00; first main tank 2:30. Allied air opening: airbase 0:25, first bomber 0:40, second refinery 1:20, Tier 2 at 1:50. Rushed ultimate weapon: built 3:20, first strike about 9:20. OTHER SOURCES: a producer estimated 15 to 25 minutes per match against 7 to 15 in Command & Conquer 3 (search extract; I could not open the page). One tournament game lasted 5:05 (search extract). GameReplays asks people not to upload games under about 4 minutes. A reviewer says the Hard computer tries to win within 10 minutes. Typical top play: 2 to 3 refineries, pressure, 4th refinery, then Tier 3.

**Why it is fun**

Something new every 20 to 30 s in the first three minutes. Scouts and raids start before the first minute ends.

**What players disliked**

GameSpot found it calmer than older titles because of lower income; others found the computer far too fast. Late game slow.

**What we had on that day**

Plan: Tier 2 at 3:00 to 6:30, Tier 3 at 7:00 to 13:00, superweapon after 20:00, length 15 to 25 minutes (docs/game-design.md 'How a match should flow'). Code: points race of about 10 minutes with free units.

**What is missing**

The first two minutes are empty compared with RA3, and the end comes too late.

**What to build**

Target: 0:20 first building done and scout out; 0:45 second building, first salvage; 1:30 end of first Ebb with a clash over the middle flats vent; 2:30 Tier 2 possible; 3:00 second extractor paid back; 4:00 to 5:00 first real attack in Falling; 6:00 to 8:00 Tier 3; 10:00 to 15:00 main battles; 13:00 to 18:00 first big strike; 20:00 most matches decided. Give every side one fast scout and two rifle squads at the start. Have the bots write these moments to a file after each match and fail the test when they drift.

**How to go beyond it**

Start matches at 0:30 before the end of Falling, so the first Ebb opens the flats just as the first units exist. Every phase change then acts as a scene change that RA3 never had.

**Needs first:** Economy; Queues; A bot that builds

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-matiz-soviet-strategy-guide
- https://www.gamereplays.org/community/index.php?showtopic=513708
- https://digitalchumps.com/2008/07/19/exclusive-interview-command-and-conquer-red-alert-3/3/
- https://gamereplays.org/redalert3/replays.php?amp=&game=6&show=faq
- https://infinitelives.substack.com/p/red-alert-3-makes-a-strong-case-for
- https://www.gamespot.com/reviews/command-and-conquer-red-alert-3-review/1900-6207164/

## 20. Factions that differ and stay fair

*Must. Confidence: High for the pattern; player opinion is a handful of posts.*

**How it works there**

Same skeleton, different bodies. Shared: power, barracks, refinery, vehicle and ship factory, three tiers, basic turret at 800, main tank at about 1,000 and 10 s, commando at 2,000, superweapons at one price. Different: how they build, expand and tech; health and price inside a role (tank 380, 480, 550 health); who has early air (Allies and Empire at Tier 1, Soviet helicopters after Tier 2); hidden economy: income card, cheaper prices or faster building, all worth about 25%. EA needed a year of patches, with single changes of 25 to 50% (reload 5 to 10 s, turret damage -50%, superweapons half price).

**Why it is fun**

You learn one language and get three ways to speak it. Reviews and Steam posts call the sides unique and mostly balanced, even years later.

**What players disliked**

Allies seen as strongest at high level, Empire harder to play; players still argued about it in 2021.

**What we had on that day**

Clear differences in building, tide phase, weakness (docs/game-design.md 'Factions'). Bot tool exists: dotnet run --project src/SpeedTest -- bots 20.

**What is missing**

No fixed anchors: turret, generator and command costs all differ a little, which makes balance hard to reason about. Tide damage bonus of 8 to 10% per faction gives one side an advantage on every map in its phase.

**What to build**

Anchor list, equal for all: basic turret 800, main tank 1,100, extractor plus hauler cost per BF earned, Tier 2 total 1,800, big weapon 3,500. Vary only method, health, speed, range, ability. Change one number at a time by 10 to 25%. Run 200 bot matches per pair and per starting phase; log win rate, first loss, unused units. Replace the hidden tide damage bonus with visible unit traits.

**How to go beyond it**

Publish balance data in the game: win rate per phase and unit. Players trust numbers they can see.

**Needs first:** Two factions in the rules; A bot that builds and techs

**Sources**

- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.08
- https://cnc.fandom.com/wiki/Red_Alert_3_patch_1.11
- https://cnc.fandom.com/wiki/Mass_production
- https://cnc.fandom.com/wiki/Robotic_assembly
- https://cnc.fandom.com/wiki/Free_trade
- https://www.gamereplays.org/community/index.php?showtopic=1050749
- https://infinitelives.substack.com/p/red-alert-3-makes-a-strong-case-for

## Surprises

- Our planned economy is about four times slower than Red Alert 3's (0.36 tanks a minute per vent against 1.5 per refinery), and players already complained that Red Alert 3's was too slow. This is the most important number to change before stage 3.
- Our tank duels last about twice as long as Red Alert 3's by calculation (20 s against 8 to 11 s), and our tanks need 8.5 s to cross their own gun range against about 2 s. Faster fights would be felt at once, even in today's build.
- Red Alert 3's threat meter gives four times more for what you lose than for what you kill, so the losing side gets new powers sooner. Our doctrine cards do the opposite and reward only the winner.
- The makers halved the price of all superweapons in the last big patch. Ours would first fire between 19 and 31 minutes, after most matches should be over.
- Code problem to fix before production exists: src/Rules/World.cs:102 stops adding units after 500 in total, and dead units never free their place. A long match with factories would silently stop producing.
- The two-vents rule for Tier 3, wrecks that become salvage at Ebb, and moving bases have no equivalent in Red Alert 3. They are our strongest points, so they should be built early.
- A locked-down Halberd (77 m) out-ranges Concord's own Sentinel turret (70 m) and Ironward's Pillbox (60 m), so base defences fail against a Tier 2 tank with no artillery needed.
- Design and code disagree on vent capture time: 20 s in docs/object-reference.md:430, 6 s in src/Rules/Match.cs:10. The reference also gives G to Guard, while Red Alert 3 uses G for crush-move.
- Not found or not certain: the general sell refund percentage, the minute of the first commander point, the PC unit cap and the average match length. The producer's 15 to 25 minute estimate comes from a search extract because the page blocked me. GameSpot, New Game Network and VideoGamer were also only seen as extracts. Most unit numbers come from the fan wiki; I checked a sample against data files from an unofficial mod built on EA's kit, and that mod changed some values (for example ore per trip).
