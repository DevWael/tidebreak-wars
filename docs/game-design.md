# Tidebreak Wars — Game Design Document

Dec 24, 2026

## At a glance

Tidebreak Wars is a real-time strategy game where the sea floods and drains the map every eight minutes, so the best time and place to attack keeps moving.

| Question | Answer |
| --- | --- |
| Genre | Base-building real-time strategy, land, sea and air |
| Platform | PC first (Windows), mouse and keyboard |
| Players | 1 to 6; the first version is 1 against the computer |
| Match length | 15 to 25 minutes |
| The one new idea | The Tide Clock: a shared, visible timer that turns land into sea and back |
| Who it is for | People who liked Red Alert 3 or Command & Conquer and want a reason to fight over water |
| Status | Playable: a race for vents, and matches with bases for one faction |
| First goal | Prove the tide is fun with grey boxes, before making more content |

Three documents describe the game. This one says what the game is and why. The [Game Object Reference](object-reference.md) holds every number. The [UI Screens](../design/README.md) show how it looks. If they disagree, the Reference wins on numbers and this document wins on intent.

## Vision

> **Changed on December 24, 2026:** the sides are real countries in two unions, NATO and the Soviet Union. See [Two unions, ten countries](countries.md), which wins wherever this page still speaks of Concord, Ironward and Meridian.

Tidebreak Wars is a fast, colourful real-time strategy game where the sea is a second battlefield and the shoreline moves every few minutes. It takes the spirit of Red Alert 3 (pulp alternate history, land–sea–air combat, a secondary ability on every unit, co-op campaign) and builds an original world, factions and signature mechanic on top.

**Pillars**

- **The sea is terrain, not a border.** Most structures can be built on water, and about half of each roster is amphibious or naval.
- **The map changes on a clock.** A visible tide cycle floods and drains lowlands, opening and closing attack routes for everyone at once.
- **Every unit has one trick.** Each unit carries a single secondary ability or stance on one key, so micro is readable and never buried in menus.
- **Three sides, three ways to build.** Factions differ in how they construct and expand, not only in unit stats.
- **Serious systems, unserious tone.** Bright colours, big silhouettes, B-movie briefings.

**What is new versus the inspiration**

| Area | Red Alert 3 | Tidebreak |
| --- | --- | --- |
| Map | Static land and sea | Sea level rises and falls on a shared clock |
| Economy | Ore nodes with a refinery beside each | Fixed seabed vents plus tide-exposed salvage |
| Factions | Three build styles | Three new build styles: prefab drops, crawling foundry, anchored flotilla |
| Top-tier play | Top-secret protocols | Doctrine cards chosen before the match, charged by combat |
| Campaign | Two-player co-op | Two-player co-op with shared tide control objectives |

**What the game will not be**

- **Not a surprise machine.** The tide never changes at random. Every flood is visible minutes ahead.
- **Not a reflex test.** A good plan at the right phase beats faster clicking.
- **Not Red Alert 3 with new paint.** No characters, unit names, music or story elements from it.
- **Not pay to win.** No unit, country or card is ever sold for an advantage.

## World and tone

> **Changed on December 24, 2026:** the year is 2035 and the Soviet Union never fell. See [countries.md](countries.md). The sea, the vents and the tone stay.

It is 1961, and the oceans have been rising and falling by tens of metres since the Halcyon Event of 1908 knocked the Moon into a tighter, lopsided orbit. Coastlines are temporary. Nations that once fought over borders now fight over high ground, deep harbours and the thermal vents the new tides uncovered.

- **Fuel of the era:** *brine-fire*, a dense energy salt that crystallises around seabed vents. It powers everything from toasters to walking battleships.
- **Look:** saturated colour, chunky readable silhouettes, each faction with one dominant hue and one material (white enamel, riveted iron, lacquered brass).
- **Voice:** live-action style briefings, hammy commanders, unit barks with personality. The stakes are world-ending and nobody is taking it calmly.
- **Music:** three faction themes that layer up as army value grows: surf-rock brass, industrial choir, steel-drum electronica.

## Core loop

A match runs 15 to 25 minutes: claim vents, expand across land and water, tech up, and break the enemy before or during a tide swing that favours you.

**Winning and losing**

- A player is out when every command and production structure they own is destroyed. Extractors, walls and defences do not count.
- When a player has no production left, their remaining structures are revealed, so nobody hunts for a hidden building.
- In team games the team wins together. A player can surrender at any time.

**How a match should flow**

| Time | What a typical player is doing | Tide |
| --- | --- | --- |
| 0:00 to 1:30 | Power, first extractor and first factory; the first hovercraft scout, take vents and collect salvage | First Ebb |
| 1:30 to 5:00 | Second extractor, Tier 2 from 2:30, first raids by hovercraft; the first ships if the harbour comes first | End of the first Ebb, first Rising and Flood |
| 5:00 to 9:00 | Tanks and ships appear in numbers, first real attack at the second Ebb; Tier 3 from 5:00 to 8:00 | First Falling (6:30) and second Ebb (8:00) |
| 9:00 to 15:00 | Main battles over the middle vents and first attacks on a base | Second Ebb, Rising and Flood |
| 15:00 to 20:00 | Large pushes timed to a phase; tide tools; the first superweapon strike ends stalemates | Second Falling, third Ebb |

The first lines come from bot matches with bases, those for Tier 3 and superweapons from a calculation (`tools/pacing.py`). None of them comes from people yet.

**Economy**

- **Brine-fire** is the single spendable resource. Extractors sit on fixed vents, on land or at sea.
- **Salvage fields** appear on the seabed at low tide. They are a finite bonus that rewards whoever controls the flats when the water drops.
- **Power** is a capacity, not a currency. Running short slows production and switches off defences.
- **Income target:** an extractor earns 720 BF a minute (600 for Meridian) and has paid for itself after 100 seconds, so expanding always tempts and always risks something. Four of them keep about one factory busy. The command structure earns a little by itself, so that a player who lost everything else can come back.
- **Salvage belongs to the tide.** Any unit on the dry flats collects it, and the Flood brings more. A ship that sinks over the flats is money for tanks at the next Ebb.
- **Comebacks:** wrecks leave 15% of their cost as salvage, and the next tide phase gives the losing side a natural pause to rebuild.

**Base building**

- Structures snap to a shared grid that covers land, flats and deep water.
- **One choice for the sea.** High ground is safe, small and free. Everywhere else the player decides: build cheap and lose the building’s work during every Flood, or pay 25% more for sea legs that lift it over the Flood or let it float on deep water, where it breaks more easily: a third more damage. The sea never destroys a building; it stops it, at a time everybody can read on the clock.
- The preview shows it before the player pays: green always dry, amber floods, blue deep.
- Each faction places buildings differently. See Factions.

**Tech tiers**

| Tier | Unlocked by | Opens |
| --- | --- | --- |
| 1 | Command structure | Infantry, scouts, light vehicles, extractors, basic defences, first doctrine slot |
| 2 | Faction tech building | Main battle units, navy, aircraft, second doctrine slot |
| 3 | Faction research building plus two vents held | Heavy and experimental units, superweapon, final doctrine slot |

**Combat rules of thumb**

- Five armour classes (infantry, light, heavy, hull, air) and five damage types. Counters are strong but never absolute.
- Units gain three veterancy ranks. Rank 3 units self-repair.
- An army has no limit. The supply of a unit only says how much it counts for. (There was a cap of 120 until December 2026; the owner did not want it.)

## The Tide Clock

Every map has three height bands (seabed flats, lowland, high ground), and an eight-minute tide cycle moves the waterline between them. The clock sits at the top of the screen for all players, so the tide is never a surprise, only a deadline.

| Phase | Length | Waterline | What changes |
| --- | --- | --- | --- |
| Ebb | 150 s | Below the flats | Flats are walkable land. Salvage fields exposed. Ships in the flats are beached: they can fire but not move. |
| Rising | 90 s | Climbing | Flats flood first. A siren and a shoreline glow warn ground units, which slow by 30% in wading depth. |
| Flood | 150 s | Over the lowland | Lowland is shallow water. Ships reach inland targets. Unstilted lowland buildings go offline. |
| Falling | 90 s | Dropping | Lowland drains first, then the flats. Stranded ships get a 10-second refloat warning. |

**Why it works**

- It creates a shared rhythm: armour pushes at Ebb, fleets push at Flood, and the two transition windows reward amphibious units.
- It makes base placement a real decision: cheap lowland space with downtime, or scarce high ground.
- It gives comebacks a hook. A player behind on land can hold until the water returns.

**What each side does in each phase**

Nobody should ever sit and wait for the water. If playtesters say “I was just waiting”, this table has failed and is the first thing to fix.

| Phase | Concord | Ironward | Meridian |
| --- | --- | --- | --- |
| Ebb | Hold high ground, lock tanks down, collect salvage | **Attack:** armour across the flats, Haulers on salvage | Defend from deep water, ambush with divers in coral |
| Rising | **Attack:** hover raids behind armour that is pulling back | Pull back or dig in on high ground, load Mules | Move barges and fleet towards the new shoreline |
| Flood | Fleet and air strikes on inland targets | Rockets and flak from high ground, Pikes hunt ships, build and repair | **Attack:** ships and floating base push inland |
| Falling | **Attack:** hit ships before they reach deep water | Line up armour for the next Ebb | Withdraw to deep water, or beach a Leviathan on purpose |

**Controls on the tide**

- Neutral **Tide Stations** on some maps let the holder delay or hasten the next phase by 20 seconds, once per cycle.
- Each faction has one late-game tool that bends the tide locally (see Commander powers).
- The player chooses the speed before the match: 8, 16 or 32 minutes, or a sea that stands still at low or high water. See [rules.md](rules.md#the-speed-of-the-sea).
- Map makers set cycle length, phase split and band heights per map. Ranked maps use the standard eight-minute cycle.

## Factions

Three sides, each with its own way of building, its own tide preference and one clear weakness.

|  | Concord of Free Harbours | Ironward Union | Meridian Compact |
| --- | --- | --- | --- |
| Identity | Wealthy trading democracies, precision and air power | Continental industrial bloc, mass and armour | Island-nation alliance, mobility and trickery |
| Colour and material | Sky blue, white enamel | Signal red, riveted iron | Jade green, lacquered brass |
| How it builds | **Prefab drops:** queue a structure, then airlift it anywhere in radar range. Fast to place, fragile while landing. | **Crawling foundry:** buildings are assembled on site by a slow, armoured Foundry Crawler and grow in visible stages. Cheap and tough, never quick. | **Anchored flotilla:** every structure is a barge that sails to its spot and anchors. It can lift anchor and relocate, on water or on flooded lowland. |
| Favours | Falling and Rising windows (air and amphibious strikes) | Ebb (armour across the flats) | Flood (the base itself moves inland) |
| Economy twist | Tankers are fast and unarmed | Extractors double as bunkers | Extractor barges can share one vent |
| Strength | Best aircraft, best single-target damage, strong support abilities | Toughest units, cheapest production, best static defence | Fastest expansion, transforming units, strongest navy |
| Weakness | Expensive, thin armour, power hungry | Slow to react, weak anti-air until Tier 2 | Fragile buildings, weak on dry high ground |
| Difficulty | Medium | Easy | Hard |

## Unit rosters

Each faction ships with 9 or 10 units; the eight below define its play. Every unit has exactly one secondary ability on the same key.

**Concord of Free Harbours**

| Unit | Tier | Domain | Role | Secondary ability |
| --- | --- | --- | --- | --- |
| Warden | 1 | Land | Rifle infantry | Deploy a folding barricade that blocks light fire |
| Gull | 1 | Air | Scout drone | Drop a sonar buoy that reveals submerged units |
| Skiff Lancer | 1 | Amphibious | Fast hover raider | Short boost that crosses wading depth at full speed |
| Halberd | 2 | Land | Main battle tank | Lock down: no movement, +40% range |
| Kestrel | 2 | Air | Strike fighter | Switch between anti-air missiles and guided bombs |
| Lamplighter | 2 | Sea | Support frigate | Flare that blinds enemy defences in an area for 6 s |
| Prism Carrier | 3 | Sea | Drone carrier | Recall drones as a point-defence screen |
| Aegis Walker | 3 | Amphibious | Shield generator walker | Overcharge the shield, then shut down for 10 s |

**Ironward Union**

| Unit | Tier | Domain | Role | Secondary ability |
| --- | --- | --- | --- | --- |
| Conscript Line | 1 | Land | Cheap infantry squad | Dig in: slower fire, heavy cover bonus |
| Stoker | 1 | Land | Flame trooper | Smoke pot that blocks line of sight |
| Mule | 1 | Amphibious | Armoured transport | Unload under armour: troops fire from ports |
| Bulwark | 2 | Land | Heavy tank | Ram: charge that crushes light vehicles and walls |
| Thunderhead | 2 | Land | Rocket artillery | Fire a slow creeping barrage along a drawn line |
| Pike | 2 | Sea | Attack submarine | Surface to use a deck gun against shore targets |
| Anvil | 3 | Amphibious | Tracked land battleship | Extend stabilisers: becomes a turret with doubled fire rate |
| Zeppelin Forge | 3 | Air | Slow airship factory | Parachute a squad of Conscripts onto the target |

**Meridian Compact**

| Unit | Tier | Domain | Role | Secondary ability |
| --- | --- | --- | --- | --- |
| Reefhand | 1 | Amphibious | Diver infantry | Submerge in any water, invisible while still |
| Tinker | 1 | Land | Engineer | Lay a floating bridge section across shallow water |
| Skimmer | 1 | Sea and air | Flying-boat scout | Land on water to become a stealthy listening post |
| Mantis | 2 | Amphibious | Transforming tank and gunboat | Change form: wheels on land, hull at sea |
| Lantern | 2 | Air | Jammer gyrocopter | Decoy burst that spawns three false radar contacts |
| Tidecaller | 2 | Sea | Mine-laying corvette | Scatter drifting mines that follow the current |
| Leviathan | 3 | Sea | Battleship | Beach itself to become an armoured fortress with a repair bay |
| Stormglass | 3 | Amphibious | Weather walker | Local squall: grounds aircraft and halves vision in an area |

## Commander powers and superweapons

Players pick three **doctrine cards** from a faction pool of nine before the match. Cards charge from damage dealt and vents held, and unlock one per tech tier.

| Faction | Sample doctrine cards | Tide tool (Tier 3) | Superweapon |
| --- | --- | --- | --- |
| Concord | Recon Sweep (reveal an area), Precision Drop (instant prefab landing), Air Cover (fighter patrol for 30 s) | **Sea Wall:** raise a temporary barrier that keeps one zone dry through a Flood | **Halo Array:** orbital mirror that burns a moving line across the map |
| Ironward | Reserve Call (free Conscript wave), Rampart Line (instant fortification line), Overtime (production +50% for 20 s) | **Pump Works:** drain a lowland zone 30 seconds early | **Quake Hammer:** burrowing charge that collapses an area and levels structures |
| Meridian | Fog Bank (stealth zone), Riptide (push or pull ships in an area), Weigh Anchor (all structures move at double speed for 20 s) | **Spring Surge:** flood one lowland zone for 30 seconds at any phase | **Maelstrom Engine:** a whirlpool that drags in and sinks units, usable on any water or flooded tile |

Superweapons take seven minutes to charge, are visible to all players from the moment they are built, and cannot one-shot a command structure.

## Map design rules

> The plan for natural maps, environments and the first ten battlefields is in [maps.md](maps.md). It wins where it differs from this list.

The map decides whether the tide is fun, so every map has to pass these rules before anyone plays it.

- **Land and water both matter.** Between 25% and 40% of the map stays dry at Flood, and between 60% and 75% is dry at Ebb.
- **Harbour at home.** Deep water reaches the foot of each plateau, so that a naval yard stands beside the base.
- **Safe start.** Each base has high ground for its command structure and at least four large buildings, plus water next to it.
- **Two routes at every phase.** There is always one way to attack by land or hover and one by sea or air.
- **Vents pull players apart.** One or two safe vents per player, the rest contested. At least one contested vent is on the flats and one is in water.
- **Deep water for each side.** Every map with water starts gives each side a basin where ships and submarines stay afloat at Ebb.
- **Fair without a mirror.** The two sides have the same land turned half around, drawn differently, and equal ways to everything. It is measured by the checker and by bot matches.
- **Two wide ramps for each base.** Each is at least 34 m wide. In the speed test a single 24 m ramp jammed, and tanks drowned in the queue.
- **Travel time.** A tank needs 45 to 70 seconds from base to base at Ebb, so an attack started at the beginning of Ebb can finish before the water returns.

The maps to choose from are in [maps.md](maps.md): four big ones. The first map was **Wadden Sea**, 640 x 576 m, for both kinds of match. It is not mirrored: the land is turned half around and every shore is drawn anew, and vents are placed so that both sides need the same time to reach theirs. The two circle maps of the first versions are only used by tests now.

## Game modes

| Mode | Players | Notes |
| --- | --- | --- |
| Campaign | 1 to 2, co-op | Three campaigns of eight missions, one per faction. Always two commanders: a friend or an AI partner who takes simple orders (hold here, strike this, take that vent). |
| Skirmish | 1 to 6 | Against AI with four difficulty levels and three personalities (turtle, rusher, tide-timer). |
| Ranked | 1v1, 2v2 | Standard tide cycle, fixed map pool rotated each season. |
| Tide War | 2 to 6 | Custom mode where the tide speeds up every cycle until the map is permanently flooded. |
| Map editor | 1 | Height bands, vents, Tide Stations and cycle settings. Ships with the game. |

Campaign missions teach one idea each: mission 2 introduces Ebb salvage, mission 4 the first Flood assault, mission 6 the faction tide tool.

**Difficulty.** The four levels are Easy, Medium, Hard and Admiral, called Recruit, Officer, Commander and Admiral in the campaign. They change how well the computer leads its army: how fast it reacts, how far it looks ahead and whether it remembers the tide. The units themselves are equally clever on both sides at every level. Hard and Admiral also have tougher units, more income and faster building: the numbers are in the [object reference](object-reference.md#difficulty-levels).

**How the computer thinks.** Neither units nor commander follow a script. Units compare the places and targets around them and take what is worth most. The commander plays many plans forward in its head, orders the best, and learns during the match how hard you hit and where you like to be at each tide. The [object reference](object-reference.md#unit-ai-and-control) has the details.

**The first hour**

A new player should understand the tide before learning anything else.

| Step | The player learns | How |
| --- | --- | --- |
| Minutes 0 to 5 | Move, attack, and that the water is coming | A tutorial with three tanks on a sandbar: leave before the flood or lose them |
| Minutes 5 to 12 | Income and building | Take one vent, build one factory |
| Minutes 12 to 20 | Attacking with the tide | Break a base that is easy at Ebb and very hard at Flood |
| After that | A full match | Easy skirmish on Storm Coast with tide hints on |

## UI and controls

The HUD keeps the map clear and puts the tide where the eye already goes. Screen mockups accompany this document.

- **Top centre:** the Tide Clock, a horizontal bar showing the current phase, time to the next, and the next two phases ahead.
- **Right, between the minimap and the build menu:** brine-fire, power used and available, the army. The top left is for hints and news.
- **Right, below the minimap:** production in six pages (structures, defences, infantry, vehicles, aircraft, ships) with a picture for each thing, tabs that show what is being made, the keys of Red Alert 3, and the tools for walls, to repair and to sell. A small wave or anchor on a picture says that the unit will find the tide against it when it is ready.
- **Top right:** match time, speed and stand-still buttons, and the minimap with the water as it is now and rings for fresh news. The build tabs go below it.
- **Left:** the latest four events, bad news first. A click goes there and selects the units.
- **Bottom centre:** selected unit card with a tile for each type, health, veterancy and the one secondary-ability button. While an order waits for a place, a strip says what the mouse does. Above it a tab for each control group.
- **Bottom left:** three doctrine cards with charge rings.

**Command model**

- Left click selects, right click orders. Attack-move, waypoints, control groups 0 to 9. The full list of orders and keys is in the [object reference](object-reference.md#unit-ai-and-control).
- **Shift puts any order behind the others.** The real way of the whole queue is drawn with the time of arrival at each step, and turns red where the sea gets there first.
- One key (F) fires the secondary ability for every selected unit type that has it ready.
- Holding V paints a tide preview on the main view: blue hatch for tiles that will flood, sand hatch for tiles that will dry.
- Units warn before a transition strands them, and idle ones move to safety by themselves. Units that are fighting or on Hold Position stay put. A setting turns this off.

**Reading the battlefield**

- **Depth has a colour.** Sand shows through where tanks can wade; water turns dark where ships can sail. This works on the lowest graphics setting.
- **Team first, faction second.** Team colour covers at least a fifth of every unit seen from above.
- **Shape tells the job.** Tanks are low and wide, artillery has a raised rack, anti-air points up. A player can name the type from the outline alone.
- **The tide has its own sound.** One siren, used for nothing else, 10 seconds before Rising and Falling.

**Accessibility from the first playable**

- Colour-blind team colours, and hatching as well as colour in the tide preview
- Every key can be changed, and no action needs two keys held with a click
- Subtitles for all speech, and a visual sign for the tide siren
- Text size, reduced flashes and reduced camera shake
- Slower game speed in single-player

## Engine and technical plan

Use Godot 4 with C#, and keep the game rules in a separate C# library that does not know Godot exists. If Godot fails the speed test below, the same library moves to Unity.

| Engine | Good for this game | Bad for this game | Cost |
| --- | --- | --- | --- |
| **Godot 4 (chosen)** | Scenes and settings are plain text, so an AI assistant can read and edit them. Loads .glb models directly. Runs tests without a window. | Fewer ready-made RTS tools. Hundreds of 3D units are not proven until we test. | Free, [no royalties, MIT licence](https://godotengine.org/license/) |
| Unity 6 (backup) | Biggest asset store and most tutorials. Clearest path to consoles. | More work is done by hand in the editor, which an AI assistant cannot see. | Free under $200K a year, then [Pro from $2,310 a seat a year](https://unity.com/products/pricing-updates) |
| Unreal Engine 5 | Best-looking graphics out of the box | Heavy C++ for a small team. Still needs our own rules engine. | [5% royalty above $1 million](https://royaltydesk.org/guides/unreal-engine-royalties) per game |
| Recoil | Made for RTS: pathfinding, networking and replays are included | Its guide says nothing about a moving sea level, so the tide would probably mean changing the engine itself. [Game code must be open source](https://recoilengine.org/articles/choose-recoil/). | Free |

**Rules for the code**

- **Same input, same result.** The rules run 20 times a second on whole-number maths with one random seed. This gives replays, automatic testing and, later, multiplayer.
- **Never use engine physics for the rules.** Engines do not promise identical results on every computer.
- **Numbers live in data files.** A balance change never needs a code change.
- **The tide is a schedule, not a surprise.** The path planner asks how deep a cell will be when the unit arrives, so the map is never rebuilt during Rising or Falling.
- **Bots play overnight.** Computer-against-computer matches run without graphics and report win rates, match length and crashes.

## Build plan

Build the riskiest thing first and stop at each gate. A stage that fails its gate is fixed or cut before the next one starts.

| Stage | What gets built | Gate to pass |
| --- | --- | --- |
| 1. Speed test | 300 grey boxes finding paths while the sea rises and falls | 60 frames a second on the target PC, and the same replay gives the same result 10 times out of 10 |
| 2. Tide toy | One grey map, one tank, one hovercraft, one ship, no base building | 5 of 8 testers ask for another round, and can explain the tide without help |
| 3. First playable | Concord against Ironward, Tier 1 and 2, economy, Easy and Medium computer players, HUD | Matches last 15 to 25 minutes, and neither side wins more than 60% of bot matches |
| 4. Vertical slice | Tier 3, doctrine cards, superweapons, one campaign mission, final art for one map | Strangers finish a match and say they would buy it |
| 5. Third faction | Meridian and its moving base | Each pair of factions is within 45% to 55% in bot matches |
| 6. Multiplayer | 1 against 1 online, then 2 against 2 | 50 matches in a row without the two computers disagreeing |
| 7. Content | More maps, countries, the first campaign | Set after stage 4 |

**Stage 1 status, December 24, 2026.** The rules pass: a 20-minute match with 300 units gave the same result in 10 of 10 replays and used about 1% of its time limit. Units spent 1.3% of their time caught by the water. On an Apple M1 Pro at 6720 x 3542 it averaged 99 frames a second with 300 units and 103 with 600, and the slowest 1% stayed above 80. The Mac also reached exactly the same match result as the Linux development computer. The gate is passed with grey boxes; measure again with real models and on the slowest PC we choose to support. Carry into stage 2: units overlap in crowds, and long ships need a hull-shaped collision.

**Stage 2 status, December 24, 2026.** The tide toy is ready to play: three vents on the seabed, tanks at Ebb, ships at Flood, hovercraft in between, against a computer with four levels. When two Medium computers play each other, a match lasts about 10 minutes, the lead changes twice and vents change hands 12 times. Whether it is fun is still open: people have to play it.

**First playable roster**

| Side | Units | Structures |
| --- | --- | --- |
| Concord | Warden, Tanker, Skiff Lancer, Halberd, Lamplighter, Kestrel, Skylift | Harbour Command, Fusion Plant, Garrison, War Hangar, Brine Extractor, Naval Yard, Radar Uplink, Airfield, Sentinel Turret, Skyguard Battery |
| Ironward | Conscript Line, Hauler, Mule, Foundry Crawler, Bulwark, Thunderhead, Pike | Command Bastion, Furnace Plant, Conscript Hall, Foundry, Extractor Bunker, Dry Dock, Tech Works, Pillbox, Flak Tower |

**Cut in this order if time runs out:** map editor for players, co-op challenges, Tide War, ranked seasons, the nine countries, the second and third campaigns, Meridian. The tide, two factions and skirmish are never cut.

## Playtest plan

Every test answers one question. Testers get no help, and we watch where they look and when they stop smiling.

| Question | How we measure it | Good sign |
| --- | --- | --- |
| Is the tide fun or annoying? | Ask for the best and worst moment | The tide is in more best moments than worst |
| Do players feel cheated by floods? | Units lost to water, by match number | Falls by half from the first match to the third |
| Is anyone waiting? | Longest stretch without an order | Under 20 seconds |
| Is eight minutes the right cycle? | Same map at 5:00, 8:00 and 10:00. The first player found 5:00 too fast | Testers prefer one clearly |
| Is a faction too strong? | 200 bot matches for each pairing | 45% to 55% wins |
| Do matches end? | Match length | Fewer than 1 in 20 run past 35 minutes |

## Biggest risks

| Risk | Why it matters | What we do |
| --- | --- | --- |
| The tide feels like a punishment | It is the whole idea | Stage 2 tests it before anything else is built |
| The game is too big | 29 units, 35 structures, 3 campaigns and multiplayer is a large studio’s workload | The cut order above, and two factions first |
| Paths break when the sea moves | Stuck units make a strategy game feel broken | Stage 1 tests exactly this |
| Online matches fall out of step | Very hard to fix late | Whole-number rules and replay checks from day one |
| A weak computer opponent | Most players never play online | Bots are built at stage 3, not at the end |
| Too close to Red Alert 3 | Legal trouble and poor reviews | Own names, looks and music; compare each unit before final art |
| The name is close to another game's | A game called [TIDEBREAK](https://store.steampowered.com/app/1864940/TIDEBREAK/), also about flooding, is already on Steam | The game is now Tidebreak Wars. No game with that exact name turned up in a web search, but it still shares a word with the Steam game, so get a trademark check before any public page |

## Decisions made

These answer the earlier open questions. Each can be reopened, but only for the reason in the last column.

| Decision | Why | Change it if |
| --- | --- | --- |
| PC first, no console version yet | Mouse and keyboard suit the genre, and one platform is enough work | The game sells and a publisher asks |
| Godot 4 with separate C# rules | Free, text-based, easy to leave | It fails the stage 1 speed test |
| Eight-minute tide cycle | At five minutes the first player found that the sea was changing too fast. A match still sees two to three full cycles | The cycle test shows a clear winner |
| An extractor earns 12 BF a second, not 6, and pays straight to its owner | Measured in tanks the old plan was four times slower than Red Alert 3, whose players already found it slow. Haulers come later for salvage, so the first bases need no traffic of trucks | Matches end before 15 minutes |
| A match with bases starts with a turret, a tank and two hovercraft | In the first bot matches two hovercraft wrecked a base in the second minute | Nobody attacks in the first five minutes |
| Sea legs are one option for all ground that floods, paid when the building is placed | One question for the player instead of three kinds of platform | Players never build without them |
| Start with 6,000 BF, not 10,000 | 10,000 let players skip the early game | Tier 2 comes later than 6:30 in tests |
| Idle ships and tanks save themselves | Losing units you forgot feels unfair; losing units you risked does not | Testers say it removes tension |
| Units and commander weigh their options instead of following scripts | The owner asked for AI that is dynamic. In tests with the same orders, units that think beat scripted ones in 97% of matches | Players cannot tell why a unit did something |
| Units are equally clever at every level | A player's own tanks must never feel dumber than the enemy's | Easy stays too hard for beginners |
| Admiral difficulty also in skirmish | The menus already offered it | It is no fun to lose to |
| Structure barges sail at 3 m/s and anchor in 10 s | Slower than every tank, so opponents can react | Testers cannot follow the moving base |
| Controls copy Red Alert 3's default keys | The owner asked for it, and players of the genre know them. Our own keys use only what its manual leaves free: B retreats to safe ground, V shows the tide preview, P stops the match while you give orders, comma and full stop change the speed, Ctrl + F lets units use their ability by themselves, Ctrl + C lets hurt ones drive to repair, and Shift queues every kind of order | Testers new to the genre struggle |
| Two factions before three | The tide can be tested with two, and Meridian is the hardest to build | Never |
| Seabed basins stay deep at Ebb | Submarines had nowhere to go for a third of the match | Fleets hide there and never fight |

## Questions only the owner can answer

- [ ] Has Tidebreak Wars passed a trademark check? A web search is not enough.
- [ ] Who is building this, and how many hours a week?
- [ ] What is the budget for art, music and voices?
- [ ] Is it a one-time purchase? Recommended: yes, with Early Access after stage 4 and no paid advantages.
- [ ] What is the slowest PC it must run on?
- [ ] Where is the original 3D asset pack? It needs to be added to the project repository.
