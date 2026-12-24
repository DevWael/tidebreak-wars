# Corrections and gaps in the Red Alert 3 research

A critic checked the three reports against the sources. Where they differ, this page is right.

## Corrections

**Claim:** War report, system 9 and surprises: 'Allied tank 60 damage each 1.0 s kills its twin in 8 s, so our duels are twice as long; raise damage 60%.'

WRONG. The reload is 2.0 s, not 1.0 s (game data: 0.2 s firing + 1.8 s reload; a GameReplays guide also says 2 s and 30 damage a second). 480 health / 60 = 8 shots, so 14 to 16 s. The Soviet tank (550 health, 35 damage, about 1.0 s a cycle) needs about 15 to 16 s against its twin. Our Halberd duel (8 hits, 2.5 s apart) takes 17.5 to 20 s, only about 1.2 times longer. DO NOT raise damage 60%. If playtesters find fights slow, try +15 to 20% first. The gap that is real is closing speed: about 2 s there against 8.5 s here to cross the own gun range.

*Source: https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (GlobalData/Weapon.xml, AlliedAntiVehicleVehicleTech1Cannon and SovietAntiVehicleVehicleTech1CannonWeapon); https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-main-battle-tank-strategy-guide&st=0*

**Claim:** War report, system 15: 'NOT FOUND: minute of the first point' and '15 purchases per faction'. Combat is described as the main source of points.

FOUND, two sources. Every player starts with 1 point at 0:00. After that the clock earns points: 1 progress a second, 360 progress = 1 point. So one point every 6:00 in the yellow heat zone, 4:00 in orange, 3:00 in red. At most 10 points a match (1 + 9 ranks), so nobody can buy all 15 powers. Combat only speeds up the clock, by at most 2 times; it is not the source. For our doctrine cards: give the first card at the start, charge from time, and let heat multiply the charge by 1.5 or 2. That fixes 'only the winner gets charge' with less risk than paying for losses directly.

*Source: game data System/PlayerTemplates.xml (InitialTechPoints=1, TechRankPointsPerSecond=1), System/PlayerTechRanks.xml (360 per rank, 9 grants), GlobalData/RedAlerts.xml (1.0 / 1.5 / 2.0); https://wiki.biligame.com/redalert3/%E6%9C%80%E9%AB%98%E6%9C%BA%E5%AF%86%E5%8D%8F%E8%AE%AE*

**Claim:** War report, system 5: low power makes build times 'about 1.5 times longer'.

WRONG. Production runs at 30% to 50% speed when power is short (MaxLowEnergyProductionSpeed 0.5, Min 0.3), so building takes 2 to 3.3 times as long, probably worse the bigger the shortage. The official manual says production 'slows to a crawl' and defences stop. Our planned 'half speed' is already right; keep it.

*Source: game data System/UnitAISettings.xml; official manual https://store.steampowered.com/manual/17480*

**Claim:** Scouting report: the fog rule rests on UseShroud=false and wiki text; 'no official English manual about fog was found'.

The conclusion is RIGHT, the proof was weak. The settings file holds stale values (start money 500 to 2,500, while the real start is 10,000), so one flag in it proves little. But the official manual has a section 'The Fog of War': areas outside sight show only terrain and civilian buildings, and all enemy units AND structures are hidden until your units return. So 'no black map' is now confirmed by the manual. 'Seen buildings stay as a frozen picture' is NOT in the manual; it rests on one wiki text, so treat it as single-source. It is still the right choice for us. The manual also labels 'unexplored terrain' on the minimap picture, so check that on a video.

*Source: https://store.steampowered.com/manual/17480 (page 'The Fog of War'); https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf; GlobalData/MultiplayerSettings.xml in the game data*

**Claim:** Refinery income: war report says 'confirmed 250 per 10 s = 25/s, pays back in 80 s'; scouting report says an 11 s arm cycle. An empty mine gives 25 a trip (war) or 60 (scouting).

The arm times in the data are 3.5 + 2 + 3.5 + 2 = 11 s, which is about 1,360 a minute; a guide measured 10 s and 1,500 a minute. Use 1,360 to 1,500. Payback is 80 to 88 s after the refinery works, and 20 s of building and the needed half power plant (400 credits) come on top. The empty-mine amount in the data is 60, not 25, and the normal mine is 30,000. The main advice survives: our planned income per vent is about 4 times lower measured in tanks.

*Source: GlobalData/GlobalDefines.xml (MOVE_TO_EXTRACT_TIME and the three others), BaseObjects/BaseOreNode.xml; https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-strategy-guide-economy-guide*

**Claim:** Radar and low power: wiki against data left as 'conflict'.

The data has PowerOutageTurnsOffRadar=false for all three sides, and the manual lists only defences and production as effects. Build it so: the minimap never depends on power. Only an enemy infiltrator freezes it, for 60 s. Our reference (object-reference.md:433, 'defences and radar switch off') should then mean the Tier 2 radar building's extra sight, not the minimap.

*Source: System/PlayerTemplates.xml; Includes/InfiltratorContainRadarFreeze.xml; official manual*

**Claim:** Spy effects.

MOSTLY CONFIRMED in the data: 2,000 credits from a refinery with a 30 s block, 60 s radar freeze, eyes around the yard for the rest of the match, 30 s of seeing all units of a kind, 30 s paralysis from the tech building, superweapon timer reset. Two additions from a guide: the spy's owner gets the full 2,000 even when the victim has less, and selling or adding a power plant does not end the blackout. NOT SOLVED: blackout length. 0.2 s per unit of power gives 20 s and 70 s; the guide says 30 s and 75 s. No single formula fits both, so do not call it 'explained'.

*Source: Includes/InfiltratorContain*.xml; https://www.gamereplays.org/redalert3/portals.php?show=page&name=allied-tip-unit-spy*

**Claim:** Engineer capture takes 3 s.

3 s is confirmed in the data and the delay came with patch 1.05 for skirmish and online. The wiki ties it to ENEMY buildings; whether neutral buildings are instant is still unknown, and the official notes give no number. The 500 credit bonus of an oil derrick is paid only for a neutral one, not for one taken from an enemy.

*Source: System/UnitAISettings.xml (CaptureWaitTime=3s); https://www.cnclabs.com/downloads/redalert3/patches.aspx; https://cnc.fandom.com/wiki/Imperial_engineer (search summary)*

**Claim:** Empire builds 'anywhere on the map with no range limit' (War, system 3). Build ranges came from 'an unofficial mod, single source'.

Both hold. Wikis agree that even Empire turrets need no build range; only walls do. A turret core is weaker: 200 health against 400. The ranges are in the original data too: Allied yard 600, Soviet yard 480 (600 in some cases), Allied hub 390, Soviet outpost 300, Soviet factory 240. Confidence can go up to high.

*Source: Allied/Structures/AlliedConstructionYard.xml, AlliedOutPost.xml, Soviet/Structures/SovietConstructionYard.xml, SovietOutPost.xml, SovietWarFactory.xml; https://cnc.fandom.com/wiki/Nanocore (search summary)*

**Claim:** Veterancy: top rank gives '+20% speed' (War, system 14).

The data gives +20% RATE OF FIRE, +25% range and +25% sight, not movement speed. Rank 2 is +25% damage and rank 3 +25% health, as reported.

*Source: GlobalData/AttributeModifier.xml (Unit_Veteran, Unit_Elite, Unit_Heroic)*

**Claim:** Music triggers and camera are 'one fan's description' and 'medium confidence'.

Both are in the data. Music states include base building, threat level, scuffles, general combat, disadvantage, even combat, few or many buildings lost. Camera: height 350 to 550, pitch 52.5 degrees, so a zoom range of only 1.57 to 1. Our 6 to 1 already beats it.

*Source: PathMusic/ScriptedPathMusicGameDynamicState.xml; System/CameraSettings.xml*

**Claim:** Submarines 'use no detector' and can be seen in the main view.

STILL OPEN. The data shows a SUBMERGED state with its own weapon class (ANTI_SUBMERGED), and only the three scouts carry a detector. Two sources say subs are missing from the minimap. Sources disagree on the main view. For us it does not matter: our own water-depth rule (see ideas) is better than either.

*Source: Soviet/Units/SovietAntiNavyShipTech2.xml, GlobalData/Weapon.xml; https://www.gamereplays.org/redalert3/portals.php?show=page&name=Soviet-tip-unit-Akula-Sub*

**Claim:** Our bot 'sees nothing extra' and Bot.cs line numbers in the reports.

The reports read the old Bot.cs (88 lines). On origin/game-ai it is replaced, and its comment calls Look() 'the one place that must leave out what is hidden'. That is not enough: World.Mind.LookAround and World.Combat.ChooseTarget also use every enemy, Foresee() measures speed from last positions of all units, Forecast copies the vent capture state, and an Attack order keeps following a target nobody sees. All five need the team's view.

*Source: git show origin/game-ai:src/Rules/Bot.cs, World.Mind.cs, World.Combat.cs, Forecast.cs*

**Claim:** The three reports disagree with each other on our numbers.

Use this ruling. Vent capture: 6 s with any unit. Enemy building: engineer only, 5 s, below 50% health. Tier 2 radar building does not unlock the minimap. Six build tabs, not four. G = crush-move, guard moves to a stance. Doctrine cards: picked in the match, charged by time x heat. Superweapon 3,500 BF. Do not add 'sees 15% further at Flood': the height rule below gives this for free and can be seen.

*Source: Comparison of the three reports with docs/object-reference.md:430-445 and docs/game-design.md:252-264*

## What none of the reports covered

- BUILDINGS AND PATHS (the largest technical risk, nobody studied it). Map regions, retreat times, vent roads and the open/closed times are computed once, when the map loads. A placed building, wall, bridge or wreck changes them. Rule to build: a Blocked layer that PathFinder.Find and World.CanStand check, a refused placement if it cuts a base off from its ramps, regions recomputed only when a wall or bridge changes, and units standing on the site are pushed out first.
- A COMPUTER THAT BUILDS. The reports cover its fog and its character, not how it chooses buildings, spends money, expands and scouts. The new Forecast only knows groups, three vents and three unit kinds. This is the main job for the first playable and needs its own developer.
- BUILDING ON WATER. In Red Alert 3 most buildings can stand on land or sea, and that is a large part of its identity. The reports barely mention it. Our version needs exact rules: which building may stand in which height band, what stilts do, and what happens to a building when the water passes it.
- AREA DAMAGE AND FLYING SHOTS. All damage today is instant and hits one unit (only force fire has a 5 m circle). Artillery, bombs, torpedoes and mines need: impact time, blast circle, friendly damage, and aiming at a place. Decide it before adding any new weapon.
- INFANTRY SQUADS. The data says 'Warden 125 x 3'. Nobody decided whether a squad is one object or three. Recommended: one object with one health number, drawn as three figures; this keeps the unit count and the path planner within limits.
- WHAT FOG SHOWS ABOUT VENTS. Vent owner and score are public today. Recommended: a change of owner is announced to everybody, but the capture ring and 'contested' show only when you can see the vent.
- DESYNC CHECK IS TOO SMALL. World.Fingerprint() leaves out unit kind, team, reload, nerve and orders, and all match state (points, vent owner, capture). Two computers could disagree without noticing. Extend it before money and buildings arrive.
- TIME BUDGET. Measured here on the new AI branch: 300 fighting units use 1.2 ms a tick on average, but the worst tick took 31.8 ms of the 50 ms limit. My small test of a sight circle with cliffs took 15 microseconds, so 30 circles a tick cost about 0.5 ms. Sight is cheap; the path search peaks are the thing to watch when buildings and 500 units come.
- FAIR SIDES. In 20 matches Hard against Hard on the AI branch, blue won only 6. That is too few matches to prove a problem, but run 200 before balancing anything on top of it.
- THE STAGE 2 GATE IS OPEN. The build plan says people must play the tide test before more is built. No report mentions it. Building can go on, but five to eight people should play this version now, and again with fog on. Fog on the present three-vent map is also the cheapest test of scouting.
- MODELS. The pack holds a model for every Concord unit and building with four detail levels, but UnitModels.cs has hand-written lists for three units (joints, muzzle, recoil, detail distances). Each new unit needs these values in a file next to the model.
- DATA FILES ARE FOR READING BY PEOPLE. Cells such as '125 x 3', '55 m (77 m locked down)' and '1,100 BF' cannot be loaded by the game. tools/extract_data.py must also write a clean number table, and sight for structures does not exist yet.
- WHEN A PLAYER HAS LOST. In the reference a player is out when all buildings except defences are gone and no construction vehicle is left. Ours counts command and production buildings; a surviving Foundry Crawler or Skylift should count too.
- NOT CHECKED BY ANYONE: average match length, general sell refund, PC unit limit, exact fog brightness, whether neutral capture is instant.
