# Red Alert 3 research: Hidden map, scouting and map objects

Collected December 24, 2026 from the manual, guides, wikis, reviews and the released mod kit data. It explains how systems work and why they are fun. We take the lessons, not names, art, story, lines or exact unit copies, and none of its data files go into this project.

**Read [corrections.md](corrections.md) first.** A second check found mistakes in these reports, and it wins where they differ. [The roadmap](../roadmap.md) wins over both.

## 1. Fog of war (two states, no black map)

*Foundation. Confidence: High on states and no black map. Medium on ghost details. Low on exact look.*

**How it works there**

CONFIRMED (game data): the multiplayer settings file has UseShroud=false, so there is no black unexplored map. Terrain, ore nodes and neutral buildings show from second 0. CONFIRMED by wiki text (search summary) plus a player guide: areas without vision are dimmed, enemy UNITS there are not drawn at all, and enemy BUILDINGS you once saw stay on screen as a frozen last-seen picture that updates only when you look again. Buildings you never saw are hidden. Fog returns as soon as vision leaves. Data flags fit this: ore nodes, tech buildings, civilian buildings and bridges are ALWAYS_VISIBLE_IN_RADAR; mission markers are HIDE_IF_FOGGED. Most player powers cannot target fogged ground (single guide); the recon sweep has an explicit exception (FOGGED_SHROUDED_CELLS_OK, confirmed). UNCERTAIN: exact brightness of the dimming, edge softness, whether the ghost also shows on the minimap, and what happens to the ghost if the building dies unseen (the rule implies it stays until looked at).

**Why it is fun**

Players plan from the first second because the map is readable. The question becomes 'what is he doing?' instead of 'what does the map look like?'. Ghosts reward scouting, and going stale keeps scouting useful all match.

**What players disliked**

No strong complaint about the fog itself was found. Reviews hardly mention it. The complaint found is that the computer ignores it (see system 12).

**What we had on that day**

README.md:124 'no fog of war'. The object reference has a Visible/Hidden/Revealed/Radar contact/Decoy table (docs/object-reference.md:355-386) but never says whether terrain is known, how unseen ground looks, or whether buildings leave ghosts. The code shows everything: Snapshot.Read copies every enemy unit, health, aim and waypoint owner state; game/Battle.cs:705-714 draws all units; game/Hud.cs DrawMap (218-240) puts all of them on the minimap.

**What is missing**

No vision data in the rules, no fog drawing, no written decision on shroud or ghosts.

**What to build**

Build it in src/Rules, not in the drawing, because targeting, bots and replays need it.
- Decision: no black shroud. Terrain, water level, vents, salvage fields, bridges and neutral buildings are always known.
- Vision grid of 4 m cells (112 x 100 on today's map), one per team, holding a count or 'visible this pass' flag plus 'last seen tick'. Refresh each unit every 10 ticks, staggered by unit number: at 300 units that is 30 stamps of about 1,500 cells a tick for a 90 m radius, which should be cheap (estimate, measure with the speed test).
- World.CanSee(team, cell) and World.Seen[team][unit]. Keep a unit visible 0.5 s after it leaves so it does not flicker at the edge.
- Ghost record per team per building: type, owner, place, health and state at last sight. Remove it when the cell is seen again and the building is gone.
- Snapshot copies only what its team may know. Drawing, sounds, tracks, wreck smoke, health bars, minimap and announcer all read the Snapshot, so nothing leaks.
- Look: fogged ground at about 55% brightness, less colour, soft 8 m edge, fade in 0.2 s and out 0.6 s (our numbers, not measured from the reference). Ghost buildings desaturated with no lights or moving parts. The tide must still animate under fog.

**How to go beyond it**

Living fog: the sea level under the fog is always true, because the clock is public. So the player sees that the enemy's flats just flooded and can work out that his tanks must have moved. Show an age mark on a selected ghost ('seen 1:40 ago, before the Flood'), and mark ghosts on lowland as 'offline now?' at Flood.

**Needs first:** Teams and units in the rules (exists); Buildings, for ghosts; A Snapshot that filters by team

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (GlobalData/MultiplayerSettings.xml, BaseObjects/BaseTechStructure.xml, BaseOreNode.xml; public mirror of the released mod kit XML)
- https://cnc.fandom.com/wiki/Radar (read through search summary, page blocked)
- https://tropedia.fandom.com/wiki/Defog_of_War (search summary)
- https://gamefaqs.gamespot.com/pc/944928-command-and-conquer-red-alert-3/faqs/55077 (search summary)
- https://forums.cncnz.com/topic/14299-ra3-mod-sdk-and-wb-faq-updated-9232021/ (search summary)

## 2. Sight ranges

*Foundation. Confidence: High on the reference numbers. Our proposed numbers are calculated, not tested.*

**How it works there**

CONFIRMED (game data). Two separate numbers per object: VisionRange (used for reacting to enemies; that meaning is from a hobby guide) and ShroudClearingRange (what you see). In game units:
- Standard unit 500. Scouts (dog, bear, scout drone) 750. Engineers 100. Soviet expansion vehicle 250.
- Command yard 1,000. Expansion outpost 750. Factories, refineries, defences 500. Barracks and basic power plants 300. Superweapons 100.
- Normal tank and rifle range 150. Basic defences 300, advanced 350. Artillery 500. Siege ships 750 to 1,000 but they still see only 500, so they need spotters.
- So a tank sees 3.3 times as far as it shoots. At tank speed 80 that is about 4.4 s from sighting to first shot.
- Two-player maps in the files put bases about 2,400 to 5,500 apart (median 3,700, about 46 s for a tank in a straight line).
- Garrisoned infantry: range x1.75 and vision x2.5 as written in the data.

**Why it is fun**

Seeing far beyond your gun gives time to choose: fight, spread out or leave. Weak eyes on engineers and long guns on siege units make mixed armies necessary.

**What players disliked**

Nothing direct found. High-ground attackers striking and withdrawing out of sight is described as strong, not as unfair.

**What we had on that day**

docs/object-reference.md and data/units.csv give sight for every unit: Halberd 70 m, Skiff Lancer 75, Lamplighter 90, Gull 110, Skimmer 95, haulers 45 to 50. Structures have no sight value at all (data/structures.csv has no such column). Code has none: MoverData in src/Rules/Map.cs:6-26 has range but no sight. Code reach already exceeds planned sight: Guard() chases at range + 60 m = 115 m for an Aggressive tank (World.Combat.cs:109) and units answer hits from 95 m (line 81).

**What is missing**

Our Halberd sees 70 m and shoots 55 m: a factor of 1.27 and only 2.3 s of warning. With fog on, fights will start by surprise. Locked down it shoots 77 m, further than it sees. No building sight. Our map is also small for its ranges: one 70 m circle covers 8.6% of 448 x 400 m, against about 3% on a 5,000 x 5,000 map in the reference game.

**What to build**

Do not copy 3.3x, because 180 m would reveal most of our map. Use a time rule: sight = weapon range + about 4.5 s of the unit's speed.
- Halberd 85 m, Bulwark 75, Warden and Conscript 70, Skiff Lancer 100, Lamplighter 105, Mantis 85, Pike 75.
- Scouts: Gull 140 m, Skimmer 130. Engineers and haulers 40 m. Long guns (Thunderhead 60, Leviathan 100, Anvil 85) stay at or below their range so they need spotters.
- Buildings: command structure 150 m, extractor and outpost 90, factories 75, defences weapon range + 15, power and barracks 50, superweapon 30.
- Add Sight to MoverData and to structures.csv. Limit Guard, Aggressive and hit-back to targets the team can see.
- Make later 1v1 maps about 600 to 700 m wide so information matters.
All values are starting points for bot runs and playtests.

**How to go beyond it**

Sight that follows the sea. At Flood, a unit on open water sees 15% further along the water and lowland infantry see 15% less. Show it as a visible ring when V is held, never as a hidden rule.

**Needs first:** Fog of war grid; Sight column for structures

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (GlobalData/GlobalDefines.xml, Weapon.xml, AttributeModifier.xml, */Units, */Structures, MapMetaData.xml)
- https://zhuanlan.zhihu.com/p/636089024 (meaning of the two ranges, search summary)

## 3. Height, cliffs and line of sight

*Must. Confidence: Medium. The existence of the effect is well supported, the algorithm is not.*

**How it works there**

Partly confirmed. Data: AttackUsesLineOfSight is on; defences and fighters carry a 'line of sight ignores buildings' flag; the observation post alone has a special clearing height of 500; the official map list includes a test map called Cliffsight. Two player guides: high ground mainly gives visibility, units may still fire upward, and cliffs and a central ridge block sight so tanks can strike from a cliff and pull back. UNCERTAIN: the exact height algorithm. No high-ground damage bonus is mentioned in the sources read.

**Why it is fun**

High ground is worth holding for what it tells you. Cliffs make ambushes possible.

**What players disliked**

Nothing found.

**What we had on that day**

Design: cliffs block sight between lowland and high ground beyond 15 m of the edge, trees block infantry sight beyond 30 m, smoke and fog block fully (docs/object-reference.md:110). Code: Map.Ground holds a height per 2 m cell (plateau 7 m, lowland 1.6, flats 0.4, basin -4.5), but nothing uses it for sight or fire. ChooseTarget checks distance only (World.Combat.cs:39-55).

**What is missing**

The rule is written but not implemented. The infantry-only tree rule and 15 m edge rule are hard for a player to see.

**What to build**

One simple rule the player can learn: you see down, not up.
- Eye height = max(ground, water) + 2 m, aircraft + 30 m, tower + 12 m.
- A cell is visible if its surface is no more than 3 m above the eye and no ridge on the ray rises above the line. Precompute rays for each radius once; walk them on the 4 m grid in whole numbers.
- Being fired on from above reveals the shooter for 3 s.
- Cut the tree rule for the first playable; keep smoke as a full blocker.
- Aircraft are seen by all units in range regardless of height, as our design says.
- Give no damage bonus for height.

**How to go beyond it**

The tide changes who can see. A ship rises 3 m with the Flood, so it can look over the lowland lip that hid the base at Ebb. Wrecks and shoals that gave cover at Ebb are gone at Flood. The V preview can show 'what I will see at Flood', which no other game of this type can offer.

**Needs first:** Fog of war grid; Sight ranges

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (SkirmishAI/AIData.xml, Neutral/Structures/ObservationPostTechStructure.xml, MapMetaData.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-macromanagement-strategy-guide
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=factionfocused-mapawareness-ii

## 4. Minimap, radar and alerts

*Must. Confidence: High except on power, where sources conflict.*

**How it works there**

The minimap works from the start: a 2008 beginner guide says radar is given at the start, and the wiki ties it to the deployed command yard. No radar building is needed. CONFLICT on power: the wiki says low power cuts it, the game data says PowerOutageTurnsOffRadar=false for all three sides; trust the data. Losing it: infiltrating the yard or an outpost freezes radar for 60 s (confirmed by data and guide). Submerged submarines never show on it (three sources). Ore nodes, tech and civilian buildings always show. Voice alerts exist for: enemy unit sighted, enemy base sighted, and a separate one for 'attacked by something you cannot see' (confirmed in data).

**Why it is fun**

The minimap is the main place to notice trouble. Giving it free means beginners are never blind. Losing it for a minute hurts without killing.

**What players disliked**

One wiki-style source notes the sighting alert for submarines gives no clue where to look.

**What we had on that day**

Design gives the minimap to the Tier 2 building: 'Radar Uplink: Unlocks Tier 2 and the minimap' (docs/object-reference.md:755), and lack of power switches radar off. Game today: minimap from second 0 with every enemy on it (game/Hud.cs:218-240). It has clicks, a camera frame and vent rings, but no fog, pings or tide overlay beyond the map picture.

**What is missing**

Tier 2 minimap is an older, harsher rule than the game we follow, and it would hide our tide overlay for the first minutes, which is our main idea.

**What to build**

- Minimap from second 0 for everyone. Change the design. The Tier 2 radar building instead gives the air-raid warning at 200 m, prefab range, and one free 60 m look every 60 s.
- Draw order: terrain with current water, fog dimming, ghosts as hollow squares, seen units solid, radar contacts as fading dots, alerts, camera frame.
- Alerts: expanding ring for own unit attacked (red), building attacked (red, larger), unseen shooter (orange), new enemy type first seen (yellow), infiltration (purple). At most one ring per 40 m per 8 s. Space jumps to the last alert, stepping back through the last 5.
- Three separate voice lines: under attack, attacked by unseen enemy, enemy sighted.
- Jammed or infiltrated: minimap freezes on its last picture with noise for 20 to 30 s, but the tide overlay and own units stay.

**How to go beyond it**

Tide-aware minimap: hold V to preview the next phase with routes that open or close for the selected units, and mark stranded enemies you can see. Contacts predict nothing; they only fade over 3 s.

**Needs first:** Fog of war grid; Ghost records; Alert events that name the unseen shooter

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-beginners-guide&st=1
- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (System/PlayerTemplates.xml, Includes/InfiltratorContainRadarFreeze.xml, BaseObjects/BaseVehicle.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=Soviet-tip-unit-Akula-Sub
- https://cnc-central.fandom.com/wiki/Radar (search summary)

## 5. Scout units and early scouting

*Must. Confidence: High on numbers. Medium on usage, from guides of 2008 to 2011.*

**How it works there**

CONFIRMED (game data). Each side has a cheap first scout from the first infantry building:
- Allied animal: 200 credits, 2 s build, 30 health, speed 100 land and 75 water, sees 750.
- Soviet animal: 225, 2 s, 150 health, speed 85 both, sees 750.
- Imperial flying drone: 300, 5 s, 100 health, speed 125, ignores terrain, sees 750, can stick to a vehicle as a bomb.
All three swim or fly, reveal hidden and disguised units within 300 (301 for one), kill infantry instantly at touch range, have a stun shout (60 s recharge), and cannot enter buildings. Infantry walk at 50, tanks at 80. A fighter plane flies at 225. Across a median 3,700 map a scout needs 37 to 44 s. Guides: 'always start with a barracks and a minimum of two scouts'; one goes to the enemy base, the other checks expansions. What to read: number of barracks, number of refineries, early airfield (first strike planes can arrive at about 0:42), tech building.

**Why it is fun**

The first minute has a small duel of its own: scout against scout, with a stun and a follow-up kill. Information is cheap, and the same unit stays useful later as spy hunter.

**What players disliked**

Guides treat being unscouted as the most common way to lose. A Soviet guide advises never opening with an engineer because you are blind.

**What we had on that day**

Gull (300 BF, 10 s, 22 m/s, sight 110) for Concord and Skimmer (26 m/s, sight 95) for Meridian. Ironward has no scout at all: its fastest Tier 1 unit is the Mule at 8 m/s with 60 m sight. Data in data/units.csv. None in code; the match has only a tank, a hovercraft and a ship.

**What is missing**

One faction cannot scout. The Gull crosses 328 m in 15 s with nothing at Tier 1 to stop it (Wardens hit ground only), so there is no scout duel. Scouts have no second job against infantry or infiltrators.

**What to build**

- Give Ironward a Tier 1 scout of its own: a fast one-man tracked wader for salvage lines. 200 BF, 5 s, 120 health, 11 m/s, sight 130, floats slowly, ability: flare that lights 40 m for 8 s.
- Make the Gull and Skimmer killable at Tier 1: let command structures and rifle infantry hit low aircraft at half damage.
- Cost 200 to 250 BF, build 5 s. All scouts reveal hidden units within 60 m.
- Start each skirmish with one free scout, so the first minute has a decision at once.
- Scouts get an 'Explore' order: visits vents, then the enemy base edge, then loops, and flees when hit.
- Show a small first-seen card at the side: new building or unit type, with a click to jump there.

**How to go beyond it**

Tide scouting: a scout can drop a cheap tide post on a sandbar (limit 3, sight 50 m, floats at Flood and drifts away after one cycle). Reading the enemy's stilts, barges and extractors before the Flood tells you which phase he is preparing for.

**Needs first:** Fog of war; Production; Infantry and light aircraft in the rules

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (Allied/Units/AlliedScoutInfantry.xml, Soviet/Units/SovietScoutInfantry.xml, Japan/Units/JapanScoutInfantry.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-beginners-guide&st=1
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=KillWill-Soviet-Infinity-Isle
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-build-order-guide-part-2-allies&st=1 (search summary)

## 6. Reveal powers, crates and permanent eyes

*Should. Confidence: High on data values.*

**How it works there**

CONFIRMED (game data):
- Allied recon sweep: player picks two points, a flight crosses at speed 500 clearing a radius of 300, leaving 2 s markers every 0.5 s. Recharge 120 s. Costs 1 protocol point. Works on fogged ground. The wiki also lists it as revealing hidden units.
- Observation post: sight radius 1,250 (2.5 times a normal unit), 10,000 health.
- A map-reveal crate exists (radius 10,000 for 10 s) but the normal multiplayer crate spawner only drops money (1,000), veterancy and heal.
- Siege weapons reveal ground when they fire (RevealShroudOnFire on all artillery and siege ships). A 2 s, 50-radius revealer object exists; that the two belong together is our inference.
- No whole-map satellite building was found in the building lists.

**Why it is fun**

Reveals are short and aimed, so the player must still guess where to look. Artillery that shows itself keeps long range fair.

**What players disliked**

The observation post was called 'a waste of time' until a patch made it very hard to kill; one guide then rated it worth taking.

**What we had on that day**

Recon Sweep card: 60 m circle for 10 s, 60 s recharge, includes submerged (docs/object-reference.md:529). Lighthouse +50% sight for infantry inside, channel buoy 40 m, Lighthouse Battery 120 m, squalls halve vision, radar contact for 3 s when someone fires from out of sight. Losing all production reveals your base (game-design.md:67). None in code.

**What is missing**

Good set on paper. Weak spots: a 60 m circle is smaller than a tank's sight, and there is no strong neutral eye like the observation post.

**What to build**

- Recon Sweep: player draws a line up to 200 m, a flight clears 45 m each side for 4 s plus a 2 s tail, includes hidden units, 90 s recharge.
- Lighthouse becomes the map's eye: capturable, sight 180 m empty, 220 m garrisoned, 6,000 health, sees submerged units within 60 m. At most one or two per map, near the middle, never close enough to see into a starting base centre.
- Any gun firing from beyond the target's sight gives a contact dot at the true place for 3 s, and artillery is fully revealed for 2 s.
- Leave map reveal out of supply crates.

**How to go beyond it**

The lighthouse beam really turns: at night-like squalls it cuts through fog and smoke along its beam, so holding it counters Fog Bank and Steam Smoke. The beam is visible to both sides, so everyone can see who owns the information.

**Needs first:** Fog of war; Capture rules; Doctrine cards

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (GlobalData/SpecialPowerTemplates.xml, System/PlayerTechs.xml, Allied/Props/AlliedSatelliteSweep*.xml, Neutral/Crates, Neutral/Props/*Revealer.xml, GlobalData/Weapon.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-macromanagement-strategy-guide
- https://cnc.fandom.com/wiki/Stealth (search summary)

## 7. Infiltrators and what each building gives

*Later. Confidence: High on effects. Medium on power duration, which is calculated.*

**How it works there**

CONFIRMED (data and two guides) unless marked. Two sides have an infiltrator: 1,000 credits, 10 s, Tier 2; speed 50 (disguiser, 75 health) or 75 (ninja type, 120 s smoke recharge, 10 s half-invisible). It is used up on entry.
Effects:
- Power plant: all power off. Data gives 0.2 s per unit of energy, so 20 s for a 100 plant and 70 s for the 350 reactor (calculated; matches the wiki; guides say 30 and 75).
- Refinery: exactly 2,000 credits, blocked again for 30 s per data (guide says about 45).
- Barracks, vehicle factory, naval yard, airfield: production stopped 30 s and all enemy units of that kind visible for 30 s. Guides add that repair drones fail and aircraft cannot dock.
- Command yard and outpost: radar frozen 60 s plus sight around it for the rest of the match (duration -1).
- Tech building: Tier 3 units paralysed 30 s; heavy aircraft crash.
- Superweapon: timer resets.
- Soviet salvage crane: simply kills the infiltrator.
- Not possible: defences, derricks, observation posts.
Disguise: copies any infantry, own or enemy. A disguised unit that swims when its model cannot gives itself away. Found by the three scouts within 300; guides add advanced turrets. Second trick: bribe converts enemy units within 65 for 1,000 credits, 10 s recharge, not heroes, scouts, harvesters, aircraft in flight or builders.

**Why it is fun**

One cheap soldier can turn a match, and the victim always has a simple answer: keep a scout at home. Each building asks a different question, so timing matters: power before an assault, airfield while planes are out.

**What players disliked**

Nothing strong found. Guides say it fails quickly against fast air or armour.

**What we had on that day**

Nothing. No infiltrator in any roster and no infiltration effects. Meridian is described as 'trickery' but has only decoys and stealth. The Tinker captures; the Reefhand hides under water (docs/object-reference.md:989-1015).

**What is missing**

A whole layer of information play is missing.

**What to build**

Build it as our own thing: Sabotage, done from the water. Do not add a suited disguise agent.
- Meridian: Reefhand gets 'Tap' at Tier 2 (upgrade 500 BF). A diver touching an enemy building that has water at its foot spends 4 s, is used up, and places the effect. Concord: an agent dropped by Skylift for 900 BF. Ironward: none, but its Extractor Bunker and Pillbox reveal within 60 m.
- Effects, one short effect each: power plant: 20 s blackout. Extractor or depot: 600 BF moved to you, never more than the victim has. Production building: stops 20 s and shows its unit type for 20 s. Command structure: minimap frozen 30 s and an eye there for 2 full tides. Tech building: enemy doctrine cards and build queue shown for 60 s. Superweapon: +60 s.
- The same building cannot be hit again for 60 s. The victim hears a clear voice line, sees a purple ping and an icon with the remaining time.
- Counter: any scout reveals within 60 m; buildings on high ground or stilts are safe from divers.

**How to go beyond it**

The tide decides the target list. At Ebb only shore buildings can be tapped by divers; at Flood every lowland building can. Attackers can plan it on the clock, and defenders know when to post a guard. The tap can also be read: if you find it, you may leave it and feed false information (decoy units shown to the enemy).

**Needs first:** Buildings and production; Fog of war; Stealth and detection; Power and economy

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=page&name=allied-tip-unit-spy
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=utow-11-shinobi
- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (Includes/InfiltratorContain*.xml, GlobalData/SpecialPowerTemplates.xml)
- https://cnc.fandom.com/wiki/Infiltration (search summary)

## 8. Engineers: capture, repair, bridges

*Must. Confidence: High on cost, 3 s and bridges. Medium on neutral delay.*

**How it works there**

CONFIRMED (data, patch history, guides): engineer 500 credits, 10 s, 50 health for the Allied one, speed 40 (slowest infantry), sees only 100, swims. Walks in and is used up. Capture takes 3 s (CaptureWaitTime=3s). Capture was instant until patch 1.05 of 4 December 2008; the delay lets defenders react. The 1.11 patch closed a loophole that skipped it. A Steam guide mentions the delay for enemy-held buildings, so neutral ones may be instant (uncertain). Entering your own or an ally's damaged building repairs it fully (data allows repair; 'fully' is from memory, not checked). Entering the bridge house restores a destroyed bridge; guides say it does nothing for a standing one. Also after 1.05, losing the command yard leaves its owner one engineer. Engineers are left out of 'select all'. Extra ability: healing tent, 10% per second for infantry, or sprint, 60 s recharge.

**Why it is fun**

A slow, weak person carrying a huge threat. Escorting and intercepting makes small stories. Bridges become a decision: destroy, hold or restore.

**What players disliked**

The change from instant to 3 s suggests instant capture felt unfair, but no direct complaint thread was found.

**What we had on that day**

Tinker (Meridian only): 500 BF, captures neutral or damaged enemy buildings in 10 s, repairs 20 HP/s, lays bridges, clears mines (docs/object-reference.md:1003-1015). Tide Station: 'capture with a Tinker or hold for 20 s' (1145). Vents: hold 20 s in the design, 6 s in code (Match.cs CaptureTime). Concord has no engineer; Ironward only the Foundry Crawler for bridge repair. Nothing in code except vent holding.

**What is missing**

Two factions cannot capture enemy buildings or, for Concord, rebuild bridges. Three different capture rules are confusing.

**What to build**

One capture rule set for all:
- Neutral objects (vent, station, lighthouse, dock): stand there uncontested. 8 s with any combat unit, 3 s with an engineer. The engineer is not used up on neutral objects.
- Enemy buildings: engineer only, building below 50% health, 5 s, engineer is used up. The owner gets a loud alarm at the start, and any damage to the engineer restarts the timer.
- Never allow capture of a command structure while it is above 25% health.
- Give Concord a Rigger and Ironward a Sapper (500 BF, 10 s, 3 m/s, sight 40), each with its own second ability: field repair point, or sandbag wall.
- Bridges: engineer or builder restores a section in 6 s for 300 BF.
- Exclude engineers from select-all; losing the last command structure leaves one engineer.

**How to go beyond it**

Tide engineering: an engineer can put an offline lowland building on stilts at half price during Flood, open or close a sluice gate that floods one lane 30 s early, or raise a stranded ship at Ebb and take it over (8 s, 40% health). Refloating enemy wrecks is a story only this game has.

**Needs first:** Buildings; Infantry; Bridges in the path planner (must handle opening and closing)

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (System/UnitAISettings.xml, Allied/Units/AlliedEngineer.xml, Includes/GenericEngineerContain.xml, BridgeEngineerContain.xml)
- https://cnc-central.fandom.com/wiki/Red_Alert_3_patch_1.05 (search summary)
- https://cncnz.com/features/technical-support-help-guides/red-alert-3-v101-v112-patch-history/ (search summary)
- https://steamcommunity.com/sharedfiles/filedetails/?id=168030674 (search summary)

## 9. Stealth, submarines and detection

*Should. Confidence: High on land detectors. Medium on how submerged subs look to the enemy.*

**How it works there**

CONFIRMED (game data): only three units carry a stealth detector, the three scouts, radius 300. That is twice normal weapon range (150) and less than half their sight (750). Detectable things: disguised infiltrator, disguised transport, tank posing as scenery (which also hides neighbours within 175 except while they fire). Garrisoned units of one kind can be invisible.
Submarines work differently: they have a 'submerged' state, not stealth, and no sonar detector exists in the data. Most weapons cannot target submerged units; torpedoes, depth charges and advanced defences can. Submerged subs are missing from the minimap (three sources) but can be seen as a hard-to-read shape in the main view (one source plus partial support; the wiki instead lists other subs as detectors, so this is disputed). A Soviet attack sub: 1,800 credits, 20 s, 1,250 health, range 150, must surface to fire normally, and has a long-range double torpedo it can fire while submerged. The scout sub: 800, 10 s, 400 health, speed 125.

**Why it is fun**

Stealth always has a cheap, early, visible answer that the player already owns. Subs reward watching the water instead of buying a detector.

**What players disliked**

The 'enemy sighted' alert without a place for subs is noted as confusing.

**What we had on that day**

Clear tables in docs/object-reference.md:355-386: Reefhand, Skimmer, Pike and Fog Bank hide; sonar 40 m from Gull buoy, listening post and Lighthouse Battery; close contact 8 m; firing reveals 3 s. No code. Pike torpedo range is 65 m, ambush at 45 m.

**What is missing**

Sonar (40 m) is shorter than the Pike's range (65) and even its ambush range (45), so a sub can sink ships from outside every detector. Ironward has no way to reveal divers or other subs. Detection sits in a 45 s cooldown ability, not in a normal unit.

**What to build**

- Two layers. Submerged: not on the minimap, not targetable without sonar or anti-sub weapons, but the camera shows a faint shape and wake when it moves faster than 3 m/s. Hidden: a still sub or diver is not drawn at all.
- Sonar radius: 70 m for buoy and listening post, 60 m passive on Lamplighter and Pike, 60 m on Naval Yards.
- Scouts and base defences reveal hidden land units within 60 m. Close contact 10 m.
- After firing: revealed 4 s to the whole enemy team, with an exact ping.
- Show the detector radius when a detector is selected or placed, and a clear eye icon over your own unit when it is revealed.
- Fair play: a hidden unit may never kill without at least one visible shot trail.

**How to go beyond it**

The tide exposes stealth. During Falling, subs outside the basins must surface or run, so the last 20 s before Ebb are a hunt. Rising water gives them the flats back. In wading water any diver leaves a trail for 5 s. Players can plan both sides because the clock is public.

**Needs first:** Fog of war; Submarines and divers in the rules; Water depth per cell at a time (exists in Map and Tide)

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (*/Units/*ScoutInfantry.xml, SovietAntiNavyShipTech2.xml, JapanNavyScoutShip.xml, AlliedAntiVehicleVehicleTech3.xml, GlobalData/Weapon.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=Soviet-tip-unit-Akula-Sub
- https://tvtropes.org/pmwiki/pmwiki.php/VideoGame/CommandAndConquerRedAlert3 (search summary)
- https://cnc.fandom.com/wiki/Stealth (search summary)

## 10. Neutral objects and what each gives

*Should. Confidence: High.*

**How it works there**

CONFIRMED (game data, most with a second source):
- Ore node: 30,000 credits by default, 250 a load in an 11 s arm cycle, 60 a load once empty (never zero). Income about 1,500 a minute per node (guide); a second collector adds nothing. Cannot be captured or destroyed. Warning at 10% left. Maps may change the amount (wiki: 30,000 to 100,000).
- Oil derrick: 500 on first capture, then 15 every 2 s (450 a minute), forever. 1,500 health, explodes. Works on water too.
- Observation post: sight 1,250, 10,000 health, no money.
- Veteran academy: new units start one rank higher; owning 2 gives two ranks and 3 gives the top rank. Shared with allies.
- Hospital, garage, airport, dry dock: heal infantry, land vehicles, aircraft in flight, or ships 2% per second, anywhere on the map, even under fire. Do not stack. 3,000 health.
- Neutral defence and a 500-energy power plant also exist.
- Garrison buildings hold 1, 3, 5, 8 or 10 infantry with 1,000 to 5,000 health; range x1.75 and vision x2.5 inside. Infantry can clear some of them.
- Bridges: 1,000 health per segment, gatehouse for repair.
- Crates: 1,000 credits, heal (100 radius) or veterancy (50 radius).

**Why it is fun**

Neutral objects tell players where to fight early. Rewards are simple enough to say in one line, and each favours a different army.

**What players disliked**

Healing buildings are 'not worth it unless you use that unit type'. The observation post was ignored before its health was raised.

**What we had on that day**

Rich table in docs/object-reference.md:1139-1164 and data/neutral_objects.csv: vent, salvage field, Tide Station, lighthouse, fishing hut, pier, pontoon bridge, buoy, wrecks, crates. Only three vents exist in code (Match.cs), worth points, not money.

**What is missing**

No healing, veterancy or income building. No garrison clearing. Lighthouse and fishing hut health and sight are weak against the reference.

**What to build**

Add four neutral buildings, all on fixed map spots:
- Tide mill (income): 300 BF on first capture, then 90 BF a minute, doubled during Rising and Falling.
- Drill hall: new units start one rank higher, limit one effect.
- Slipway: ships and amphibious units heal 1.5% a second within 120 m, not map-wide. Field workshop: the same for land vehicles.
- Lighthouse as in system 6.
Keep per map: 1 Tide Station, 1 to 2 income, 1 of the others.
Garrison: range +25%, sight +50%, flame and grenades clear it, the building shows the number of troops. Show owner flags and a one-line label with the benefit on hover.
Salvage and vents never fall to zero, so a late match can still finish.

**How to go beyond it**

Neutral objects that change with the sea: the shipwreck is a garrison and salvage at Ebb and a reef at Flood; the pontoon opens or blocks a channel; a drowned bunker surfaces only at Ebb. The minimap shows the next moment each one becomes reachable.

**Needs first:** Capture rules; Economy; Infantry for garrisons

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (BaseObjects/BaseOreNode.xml, BaseCivilianStructure.xml, BaseBridge.xml, Neutral/Structures/*, GlobalData/GlobalDefines.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-strategy-guide-economy-guide
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-macromanagement-strategy-guide
- https://strategywiki.org/wiki/Command_&_Conquer:_Red_Alert_3/Tech_buildings (search summary)
- https://cnc.fandom.com/wiki/Tech_buildings_(Red_Alert_3) (search summary)

## 11. Map design

*Must. Confidence: High on sizes and designer principles. Internal map names could not be matched to the shop names.*

**How it works there**

CONFIRMED (map list in the data): 2-player maps 4,000 x 4,000 to 6,800 x 4,800 play area, starts 2,424 to 5,507 apart (median 3,700). 4-player 4,500 to 6,800 square. 6-player 6,000 to 6,500. So size grows slowly with players. From the map designer's blog: each start has 2 ore nodes; one more towards the enemy, one more in a far corner or on water. Garrisons are placed by distance to choke points, nodes and points of interest. Derricks and tech buildings go where early fights should happen. Players get a choice between a risky expansion near the enemy and a safe one to the side. How much a map is about ships is set by water area plus ore nodes at sea. Tech buildings are used to pull players off their island. Example (Infinity Isle): 2 nodes at home, 1 in the water behind, 1 on the ridge ahead, 1 in the water below it, 2 derricks, observation post in the exact centre that sees to the enemy's ridge node, one ground entrance per base, ground route much longer than the air line. Bridges: up to five on one map. A Giant Bomb review says no multiplayer map is fully dry.

**Why it is fun**

The map creates the story: a safe start, an early race for derricks, a risky choice, then a second front at sea.

**What players disliked**

User reviews: ships have few useful targets, and running sea and land together became unwieldy. A hostile forum post: slow travel in team games. Players say Empire is weak on small maps with few building spots.

**What we had on that day**

Good rules in docs/game-design.md 'Map design rules': two routes in every phase, contested vents, two 34 m ramps, tank 45 to 70 s base to base, basin per side. One map: 448 x 400 m, three vents, bases about 328 m apart, 50 s for a Halberd in a straight line, all in src/Rules/Map.cs Shape().

**What is missing**

Travel time already matches the reference (46 s against 50 s), which is good. Missing: rules for information (what can be seen from where), neutral placement, expansions with different risk, and maps as data instead of code. Only half the vents of the written test map exist.

**What to build**

Add to the map rules:
- 2 home vents, 1 safe side vent, 1 risky forward vent, 1 deep-water vent per player, 1 shared centre objective.
- First contested object reachable by a scout in 15 to 20 s and by infantry before 1:00.
- The central eye sees the risky vents but not the enemy base.
- At least 2 routes per base that no single defence covers, and one approach out of sight for each.
- Ships must reach at least 2 valuable targets in every phase, 3 or more at Flood.
- No permanent single entrance: if land has one at Ebb, water opens a second at Flood.
- Size: 1v1 600 to 700 m, 2v2 800 m, 6 players 950 m.
- Move maps to files (height bands, vents, neutral objects, starts) and write a checker that measures each rule per phase, using the path planner and the vision code.

**How to go beyond it**

Each map is four maps. Show a 'tide atlas' on the loading and map-choice screens: four small pictures for Ebb, Rising, Flood and Falling with routes marked. Add one signature event per map, such as a sandbar crossing open for 70 s or a harbour that drains around moored ships.

**Needs first:** Map files; Vision code for the checker; Neutral objects

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=news&news_id=397418
- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (MapMetaData.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=factionfocused-mapawareness-ii
- https://www.gamereplays.org/RedAlert3/portals.php?show=page&name=map-walk-though-part-1-ranked-maps
- https://www.giantbomb.com/reviews/command-conquer-red-alert-3-review/1900-84/ (search summary)
- https://www.gamespot.com/command-and-conquer-red-alert-3/user-reviews/2200-319389/ (search summary)

## 12. How the computer player deals with fog

*Foundation. Confidence: High on income. Medium on sight cheating: strong player consensus and fitting data, no official statement.*

**How it works there**

Income cheat CONFIRMED in the data under the name ResourceMultiplierCheat: 100% listed for Easy, 200% for Brutal, nothing for Medium or Hard. Fog: players report that the computer sees everything; forum claims only. The data fits but does not prove it: target rules pick 'safest enemy structure', 'nearest harvester' and so on with no visibility condition, and the computer builds a detector as soon as an enemy infiltrator exists anywhere, on Medium and above, without having seen it. It still acts out scouting: Soviet and Imperial personalities send one scout in the first 90 s on Medium and above, and idle fighters run a 'scout aircraft' state (which really guards near its airfield). Capture behaviour by level: Easy goes for tech buildings only while holding less than 75% of a fair share; Medium up to 100%, in a 30 s window every 120 s; Hard up to 125%, money and academy first; Brutal without that limit.

**Why it is fun**

Pretend scouting looks alive. Fair-share rules leave something for weaker players.

**What players disliked**

Clear complaints: artillery and aircraft hit things nobody could have seen, and support powers land on hidden infantry. Brutal's double income is called cheating.

**What we had on that day**

Bot.cs:6 claims the bot 'sees nothing extra'. That is true only because nobody has fog. ChooseVent counts every living unit near each vent (Bot.cs:76-79). ChooseTarget and Guard loop over all enemies (World.Combat.cs:44, 111). Design promises: only Admiral gets +25% income and the menu says so; Hard scouts every 60 s.

**What is missing**

When fog arrives, the bot becomes a full map cheat unless it is rewritten to read team knowledge.

**What to build**

- Give the bot the same filtered view as a player: seen units, ghosts, contacts. Put that view in the rules (TeamView) and pass only that to Bot, so it cannot cheat by accident. Add a test: moving an unseen enemy unit must not change the bot's orders.
- Memory: last-seen army strength per map area, fading by half every 45 s. Unknown areas count as a guess from game time and difficulty.
- Scouting by level: Easy one trip at 0:30. Medium every 120 s. Hard every 60 s, plus one look at the enemy base before every attack and before each tide change.
- Support powers and artillery only on seen targets, or ghosts for buildings.
- Easy leaves half of the neutral objects, Medium a fair share, Hard fights for money first.
- Say it on the difficulty screen: 'This computer sees only what its units see.'

**How to go beyond it**

A 'what the computer knew' replay view: switch the fog to the opponent's side after the match and show why it attacked where it did. It proves fairness, teaches scouting, and helps us debug the bot.

**Needs first:** Fog of war in the rules; Ghost records; Scout units

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (SkirmishAI/Personalities/CoopBasePersonality.xml, SkirmishAI/States/AlliedBaseStates.xml, SovietBaseStates.xml, AITargetHeuristicLibrary.xml)
- https://steamcommunity.com/app/24800/discussions/0/523897277917003373/
- https://www.gamereplays.org/community/Help_I_am_getting_DESTROYED_by_the_Medium_AI-t436161.html (search summary)

## 13. Deception and jamming (where we can lead)

*Later. Confidence: Medium. Our proposal, only lightly based on the reference.*

**How it works there**

Mostly small tricks on units: disguise as any infantry, transport that looks like another vehicle, tank that looks like scenery, hiding neighbours within 175 while they do not fire, 10 s of half-invisible smoke. The radar freeze lasts 60 s. No false radar contacts or player-placed decoys were found in the files read (not an exhaustive search).

**Why it is fun**

Tricks that work once and that a careful player can catch.

**What players disliked**

Nothing found.

**What we had on that day**

More ambitious on paper: Lantern decoys (three contacts, 20 s) and jamming field 35 m, Ghost Fleet (six false ships, 30 s), Fog Bank, Steam Smoke, squall (docs/object-reference.md:360-385, 546-565). No code.

**What is missing**

Depends on radar contacts, but normal play makes few of them: only shots from out of sight, for 3 s. So decoys look different from everything else and fool nobody.

**What to build**

Create ordinary contacts first. The Tier 2 radar building shows moving vehicles and ships within 150 m as anonymous dots, refreshed every 2 s, outside sight. Then decoys match real dots in size, speed and refresh. Looking at one with real sight for 1 s, or a scout, removes it. Limits: 12 decoys per team, 20 s life, never on the main view. Jamming adds noise dots instead of removing accuracy, which is easier to read than a 40% miss chance. Ship this after the basic fog is liked in tests.

**How to go beyond it**

Tide deception: decoy ships must obey the tide and beach at Ebb like real ones, so a sharp player spots a fake that sails over dry sand. Fog Banks drift with the current, always the same way in each phase, so both sides can predict them.

**Needs first:** Fog of war; Minimap contacts; Radar building; Stealth and detection

**Sources**

- https://github.com/MetaIdea/sage-ini-xml-source-code/tree/main/C%26CRedAlert3/data (Allied/Units/AlliedAntiVehicleVehicleTech3.xml, Japan/Units/JapanLightTransportVehicle.xml, JapanInfiltrationInfantry.xml)
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=allied-tip-unit-spy

## Surprises

- There is no black map in the reference game. The setting UseShroud is false in its own multiplayer file. Only units and never-seen buildings are hidden, so our fog should be a dimming, not a blackout.
- The released mod kit's XML files are mirrored publicly on GitHub and hold exact numbers for almost everything in this topic. I read them for facts only and copied nothing into our project. The exact patch version of the files is not stated, so final patch values may differ in places.
- A tank there sees 3.3 times as far as it shoots. Ours would see only 1.27 times as far (70 m against 55 m), and in Lock Down it shoots further than it sees. With fog switched on, our planned numbers would feel like constant ambush.
- Our sonar (40 m) is shorter than our submarine's torpedo range (65 m), so as written a Pike can kill from outside every detector.
- Our structures have no sight value anywhere in the data, and Ironward has no scout unit at all.
- Our design unlocks the minimap only at Tier 2. The reference gives it from the first second. Ours would hide the tide overlay, our main idea, for several minutes.
- Our code comment says the bot sees nothing extra, but it counts all enemies near every vent. This becomes a map cheat on the day fog is added.
- Travel time between bases already matches: about 46 s median there, about 50 s for our Halberd, both in a straight line. Our weapon ranges are about four times larger relative to the map, so bigger maps would help scouting matter.
- Submarines there seem to use no detector at all. They are missing from the minimap, but an attentive player can see their shape in the water. The wiki disagrees, so check on video before relying on it.
- Owning two or three veteran academies stacks: new units start at rank two or three.
- Power blackout from infiltration scales with the size of the plant (0.2 s per unit of power). This explains why guides and wiki disagree on 20, 30, 70 and 75 s.
- Two sources disagree on low power and radar: the wiki says it turns off, the game files say it does not.
- Several pages (C&C wiki, StrategyWiki, GameFAQs, TV Tropes) refused direct reading. Facts marked 'search summary' come from search result text and are weaker. No official English manual and no designer statement about fog was found.
