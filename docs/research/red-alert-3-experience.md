# Red Alert 3 research: Controls, look, menus and campaign

Collected December 24, 2026 from the manual, guides, wikis, reviews and the released mod kit data. It explains how systems work and why they are fun. We take the lessons, not names, art, story, lines or exact unit copies, and none of its data files go into this project.

**Read [corrections.md](corrections.md) first.** A second check found mistakes in these reports, and it wins where they differ. [The roadmap](../roadmap.md) wins over both.

## 1. Command response and order queueing (control feel)

*Foundation. Confidence: High for keys and complaints; medium for the 25% reverse speed.*

**How it works there**

CONFIRMED (Uprising manual; StrategyWiki mostly agrees for the base game): left select, right order; A attack-move, D reverse, G force move, Ctrl force attack, both buttons + drag draws a formation at the speed of the slowest unit, Alt = waypoints, Ctrl-Z planning mode, F ability, S stop, stances Alt+A/S/D/F, Q whole army, W or double-click same type on screen, double W whole map, Tab / Shift-Tab subgroup, N cycles collectors, E/R/T/Y/U/I open the build tabs, Z sell, C repair, Space jumps to the last radar event. The manual says Ctrl-X scatters; other lists say X. Several orders can wait only through Alt waypoints or planning mode, not Shift. SINGLE SOURCE: reverse move is 25% slower than forward (GameReplays guide). SINGLE SOURCE: Shift+Space shows every health bar.

**Why it is fun**

Every hand movement gets an answer at once. One ability key for every unit makes clever play possible without menus.

**What players disliked**

Game Informer said the interface is 'hamstrung by its failure to let players effectively queue orders'. A Steam player objected to planning mode where others use Shift-click. RA3 designer Greg Black named pathfinding and UI responsiveness as the two things in the engine that 'always drove me nuts'. A player blamed ignored orders; another answered it was network lag.

**What we had on that day**

Very complete already. All RA3 mouse orders, stances, groups, planning, waypoints, formation line: /data/tidebreak/game/Battle.cs:271-376 and :565-620. Orders wait for the next rules tick, at most 50 ms (Battle.cs:144-166, TickLength line 9). Gaps in code: Alt queues only when held with a click and Shift does nothing for orders (Battle.cs:287, :565); box selection tests only the middle point of a unit (Battle.cs:562); queued orders show as loose dots, not a line (Battle.cs:727); there is no key that shows all health bars; keys are fixed (Battle.cs:352-375) although the design says every key can be changed (docs/game-design.md:283).

**What is missing**

Shift-queue, drawn order lines, key rebinding, control-group bar on screen, add-to-group, cursor shapes. RA3 players complained about exactly these.

**What to build**

Build in this order: (1) Shift + right-click = queue after current order, for every order kind; keep Alt as a second way. Shift + left stays add/remove. (2) Draw the queue as a thin line with a dot per step: green move, orange attack-move, red attack; show for selected units while Shift is held and 1.5 s after an order. (3) Ctrl+Shift+number adds to a group; a row of group tabs above the unit card with number, main icon, count, lowest health, red flash when hit; click selects, double-click jumps. (4) Cursor shapes: move, attack, attack-move, capture, garrison, blocked, 'will flood' (wave icon) and 'will dry' (anchor icon). Our text advice in Hud.cs:303-332 becomes icon + seconds. (5) Box selects a unit if any part of its footprint is inside; fighting units win over haulers when both are in the box; Ctrl+drag takes everything. (6) Rebindable keys with presets Classic (RA3), Grid, Left-handed, plus a conflict warning. (7) Feedback budget: ring, click sound and crew answer in the same frame as the click; the unit itself must turn or start within 2 ticks (100 ms).

**How to go beyond it**

A tide-aware queue: each waypoint shows its arrival time and turns red if the ground floods or dries before the unit gets there or gets back. No other game can do this, and we already have the maths (Hud.cs:320-332). Add 'wait for the tide' as a queued step (hold W-wave cursor: go when Ebb starts).

**Sources**

- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf
- https://strategywiki.org/wiki/Command_&_Conquer:_Red_Alert_3/Controls
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-beginners-guide&st=2
- https://gameinformer.com/games/command__conquer_red_alert_3/b/pc/archive/2009/09/22/review
- https://www.gamereplays.org/redalert3/portals.php?show=news&news_id=633194
- https://www.ageofempires.com/news/age-of-empires-iv-update-17718/

## 2. Camera

*Must. Confidence: High on the complaint and pitch; medium on heights because sources differ (450 in XML, about 550 in memory) and per-map values exist.*

**How it works there**

CONFIRMED controls (manual): arrows scroll, right-drag fast scroll, wheel zoom, middle drag or keypad 4/6 turns, keypad 5 or double middle-click resets, H base, Ctrl+J/K/L/; saves a view. NUMBERS (modders, two sources agree on pitch): default pitch 52.5 degrees; a posted CameraSettings.xml shows default max height 450 engine units; a memory reading of Uprising gives about 550 far and 350 near, so the zoom range is small (about 1.6 to 1). Far clip 1800 units. Values can be overridden per map. No tilt control. Frame rate locked at 30.

**Why it is fun**

A fixed steep angle makes ranges easy to judge, and the fast right-drag makes the map feel small.

**What players disliked**

The most repeated RA3 view complaint is that the camera is too close: Armchair General ('doesn't pull back far enough'), Steam threads, and several zoom-removal mods. Age of Empires IV and Tempest Rising got the same complaint; AoE IV added a wider mode but stopped there because further out hurt selection and readability.

**What we had on that day**

Height 55 to 330 m, normal 205 (Battle.cs:57, :439), so 6 to 1. Pitch is fixed: height to distance 1:0.72 = 54 degrees (Battle.cs:479), field of view 40 (Battle.cs:17). Edge scroll, right-drag, turn, 4 bookmarks, smooth zoom (Battle.cs:456-481). The camera ignores ground height, zoom goes to the screen centre, no rotation snap, no scroll-speed setting (SettingsScreen/Video.cs have none). A normal tank is about 60 pixels long at 1080p.

**What is missing**

We are already wider than RA3. Missing: zoom to the mouse, scroll-speed and edge-scroll settings, a flatter angle when close, icons when far, spectator/cinematic camera, camera shake.

**What to build**

Keep pitch 54 degrees from normal to far. From zoom 120 down to 55, ease the pitch to 38 degrees so close view shows horizon, waves and unit faces. Zoom towards the mouse (setting, on). Follow the ground height with a 0.3 s ease. Settings: scroll speed 50-200%, edge scroll on/off, right-drag speed and invert, zoom speed, rotation lock. Mild shake only for blasts within the view: ship death 0.25 m for 0.3 s, superweapon 1.2 m for 1.5 s, slider 0-100%. Above zoom 260 fade in small flat type icons (see readability). Raise far limit to about 420 for 4-6 player maps after measuring frame rate.

**How to go beyond it**

Player-set 'tide view' key: pull straight up and look down at the whole map with the flood forecast painted, release to snap back. Beyond All Reason is praised for one continuous camera from whole map to single unit; do the same.

**Needs first:** Unit type icons

**Sources**

- https://ppmforums.com/topic-29064/camera-height/
- https://wap.gamersky.com/gl/Content-138500.html
- https://www.moddb.com/mods/red-alert-3-reloaded
- https://github.com/RichardCarolJ/Red-Alert-3/releases/tag/v1.1
- https://armchairgeneral.com/command-conquer-red-alert-3-pc-game-review.htm
- https://www.ageofempires.com/news/age-of-empires-iv-update-17718/
- https://blog.alanliang.dev/beyond-all-reason-first-thoughts/

## 3. Battle screen layout and tooltips

*Foundation. Confidence: High for the layout (manual text); exact pixel sizes are my design, not RA3's.*

**How it works there**

CONFIRMED (manual, Uprising): minimap top right with unexplored, visible and enemy areas; threat meter, credits and command points beside it; six build tabs under it on the right edge (production structures, support structures, infantry, vehicles, aircraft, navy); selected unit with its big ability button bottom right; support powers bottom left; co-commander panel; waypoint markers. A shaded sweep covers a build icon as it progresses and the icon flashes when ready; repeated clicks queue and show a number. Units can be built from the sidebar while looking elsewhere. Patch 1.05 added ammo pips to portraits, and progress bars that stay visible while paused.

**Why it is fun**

Production never pulls you away from the fight. You build with the left hand while the right hand commands.

**What players disliked**

One RA3 reviewer called the interface 'foggy and not responsive'. Console players disliked fiddly ability keys. Tempest Rising: small, near-identical icons and undersized tooltip text (Shacknews).

**What we had on that day**

Design has the full layout with four tabs (docs/game-design.md:252-264, design/screens/C-Hud.dc.html). Code has: tide clock top centre (Hud.cs:135-159), score top left (:161), minimap bottom right (:46, :218), selection box with tiles bottom left (:252-289), messages (:291). All sizes are fixed pixels, drawn by hand in the engine's fallback font (Hud.cs:16) with words like 'Tank' in place of icons (:286). No tooltips, no buttons, no sidebar, no resource bar.

**What is missing**

No production interface, no icons, no tooltips, no fonts or skin of our own.

**What to build**

Rebuild the HUD with real Godot controls anchored to corners; keep hand drawing only for bars over units and the minimap. Layout at 1080p: tide clock top centre 600x92 (keep); brine-fire + income per minute, power bar, supply top right; right column 340 px: minimap 336x300 on top, then tabs, then 3-wide build grid with 96 px icons; unit card bottom centre; three doctrine cards bottom left; alerts stack left, max 4. Tabs E structures, R defences, T infantry, Y vehicles, U aircraft, I ships as in RA3 (our design has 4 tabs; RA3's 6 keys need 6). Build icon: clock sweep, seconds left, queue number, green pulse when ready, grey + one-line reason when blocked ('Needs War Hangar'). Left click +1, Shift +5, right click hold then cancel. Tooltip after 0.35 s with name, cost, time, supply, tier, 'strong against / weak against' with icons, ability and key, and one tide line ('Drowns at Flood', 'Beached at Ebb'). Interface size 80-150%; safe margins for ultrawide.

**How to go beyond it**

Every build icon carries a small tide strip showing whether the unit will be useful when it is finished ('ready in 0:28, flats flood in 0:41'). Ghost buildings show 'offline 90 s of every 5 min here' while placing. Tempest Rising was criticised for look-alike icons and tiny tooltip text: test icons at 64 px in grey.

**Needs first:** Economy and production in the rules; Icon set for all units and buildings

**Sources**

- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf
- https://ppmforums.com/topic-21314/red-alert-3-patch-105-released-and-up-for-download/
- https://cooperativecake.com/command-conquer-red-alert-3/
- https://www.shacknews.com/article/144128/tempest-rising-review-score

## 4. Alerts, announcer and minimap events

*Must. Confidence: Medium: the list is a fan wiki read through a machine summary; no source gives RA3 cooldown times, so ours are design values.*

**How it works there**

A fan wiki lists about 150 announcer lines for the Allied side alone (single source). Groups: attack warnings split by target (base, construction yard, critical structure, collector, unit, ally); separate warnings for no money and no command points; enemy superweapon detected and launched; own power ready; enemy aircraft, engineer, commando or base seen; building started, done, upgraded, sold, cancelled; tech building captured; credits milestones; countdowns at 20, 15, 10, 5, 3, 1 minutes and 30, 10 seconds; ally beacons; victory, defeat. Space jumps to the event (manual). Patch 1.08 added a 'player defeated' sound for 3 or more players.

**Why it is fun**

You can look at one fight and still feel in charge of the whole map.

**What players disliked**

A co-op reviewer lost half a base and did not notice any signal. GameSpot disliked commander clips that covered the minimap at the worst moment.

**What we had on that day**

24 announcer files, 15 kinds, with repeat pauses, a waiting line that drops news older than 5 s, and urgent lines that cut in: Voices.cs:16-22, :55-77. Attack warning only when the fight is off screen, 20 s apart (Battle.cs:206-216). No mark on the minimap when attacked; Space goes only to the newest event (Battle.cs:366, :34). Text messages: 3 lines, 5 s, not clickable (Hud.cs:26, :291).

**What is missing**

No minimap pings, no event history, no per-target warnings, no visual twin for sound.

**What to build**

One Alert system: kind, place, priority, minimum gap, voice, sound, text, colour, minimap mark. Priorities: 1 siren/superweapon launch, 2 command building or base hit, 3 hauler or extractor hit, 4 army hit off screen, 5 lost vent, 6 blocked (funds, power, supply), 7 finished work. Same kind + within 60 m is merged for 15 s; base warning 10 s gap, army 20 s, funds 15 s. Minimap: ring shrinks from 60 to 10 px in 0.8 s, then blinks 6 s, red attack, yellow warning, blue ally. Alert cards on the left are clickable. Space steps back through the last 8 events, starting again at the newest after 4 s. A screen-edge arrow points to the newest priority 1-3 event. Start with about 60 lines per side (3 voices each for the common ones).

**How to go beyond it**

Tide warnings that name YOUR risk instead of a general siren: '7 tanks will drown in 20 s', click selects exactly those units, B sends them home. A setting for 'calm / normal / talkative' announcer. Every alert has a visible sign, so the game works muted.

**Needs first:** Economy, bases

**Sources**

- https://wiki.biligame.com/redalert3/%E7%9B%9F%E5%86%9B%E5%89%AF%E5%AE%98
- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf
- https://www.shacknews.com/article/57583/red-alert-3-patch-v108
- https://cooperativecake.com/command-conquer-red-alert-3/

## 5. Readability of units and state

*Foundation. Confidence: High on complaints; medium on RA3 details.*

**How it works there**

Bright team colours on toy-like, exaggerated shapes; a coloured outline around selected units and structures (seen in trailer and beta; some players wanted it off); rank icon over veterans; ability changes the shape of the unit (deployed, transformed). Heroic units got their own firing effects for some units in patch 1.05. Side armour takes 105% and rear 110% damage on the main Allied tank (single source, fan wiki) although the manual says 'considerably more'.

**Why it is fun**

You know at a glance who is strong, what is dangerous and what just changed.

**What players disliked**

Bright palette plus many ability effects made some fights unreadable for a C&C Remastered forum user. AoE IV and Tempest Rising reviewers also lost units in clumped fights. A beta player disliked permanent coloured outlines, so make them a setting.

**What we had on that day**

Rules are written (docs/game-design.md:268-272: team colour over a fifth, silhouette tells the job, depth has a colour). Code: only two hard-coded team colours (UnitModels.cs:12), green selection ring (Battle.cs:739-748), health bars only when hurt, hovered or selected (Hud.cs:205), damage smoke under 60% (Battle.cs:715), 'Swamped/Beached' text (Hud.cs:213), tracks and tracers tinted by side (Battle.cs:199). In our own flood screenshot tanks at rest overlap into one mass and ships overlap (design/shots/flood.jpg).

**What is missing**

No player colours, no colour-blind sets, no hover outline, no ranks, no range or ability display, no far icons; crowds overlap.

**What to build**

(1) Team colour table of 8, with 'classic' and three colour-blind sets, plus a mode 'me blue, allies green, enemies red'. (2) Outline on hover and selection through a depth/stencil or enlarged back-face pass, 2 px, brighter for hover; an outline seen through smoke, trees and buildings. (3) Health bars: setting 'hurt only / always / selected', and Shift+Space or Alt-hold to show all. Bar width by size class; thin gaps every 500 health so big units read as big. (4) Rank chevrons (1, 2, gold) and a small glow on heroic guns. (5) Selected artillery and defences show a range ring; F-hold shows the area of the ability. (6) From zoom 260, flat icons: triangle air, diamond tank, circle infantry, hull shape ship, with a small job mark. (7) Test: grey-scale screenshot at normal zoom, 10 people, each names the unit in 1 second; 90% right or remodel. (8) Fix standing overlap in the rules first.

**How to go beyond it**

Show the tide state on the unit itself: water line on hull, dripping after leaving the sea, weed and mud after a flood, listing ship when beached. State read from the model, not from text.

**Needs first:** Hull-shaped collision and spacing in the rules

**Sources**

- https://www.gamereplays.org/redalert3/portals.php?show=page&name=7_important_things_ra3_trailer
- https://forums.anandtech.com/threads/red-alert-3-yellow-borders-around-units.224405/post-26581063
- https://www.cravingtech.com/command-and-conquer-red-alert-3-review.html
- https://ppmforums.com/topic-21314/red-alert-3-patch-105-released-and-up-for-download/
- https://wiki.biligame.com/redalert3/%E5%AE%88%E6%8A%A4%E8%80%85%E5%9D%A6%E5%85%8B
- https://steamcommunity.com/app/1213210/discussions/0/1864994060719640003

## 6. Water and the moving shore

*Must. Confidence: High on praise; nothing found on the method.*

**How it works there**

CONFIRMED by five reviews: the water was the most praised part of the picture ('perhaps the best-looking water ever seen in an RTS'; 'best water ripple effects I've ever seen in an RTS'). Ships and blasts visibly disturb the surface, and it reflects the battle. About 60% of the engine was rewritten for graphics and network (forum summary of a developer interview). NOT FOUND: any technical description of the water method; do not assume one.

**Why it is fun**

The sea feels like a living thing you fight on, not a blue floor.

**What players disliked**

Some RA3 maps had so much water that land play suffered; shore crossings broke pathfinding. Beauty must not hide where a tank can stand.

**What we had on that day**

Strong base: depth colours, two wave layers from 16 frames, shore foam that breathes, rolling breakers, whitecaps, wakes and boiling water painted into a trail map (game/water.gdshader, Trails.cs, Battle.cs:628-635), flood preview stripes. Limits: the surface is a flat plane (Terrain.cs, PlaneMesh 3000 x 3000), so no real swell; blasts add foam and spray but no moving rings; no reflections by choice (comment in shader); shore wetness and moving flood front are not separate effects; swell of ships is a sine by unit number, not the drawn wave (Battle.cs:652).

**What is missing**

Interactive ripples, real wave height, a dramatic incoming flood edge, wet sand, underwater objects, reflections of fire.

**What to build**

(1) Ripple map 512 x 512 over the visible area, updated in a compute or viewport pass at 30 Hz with the simple two-buffer wave equation; ships push along the hull, shells and deaths add rings; use it to bend normals and brighten foam. (2) Displace the surface with 3 long waves, 0.25 m high in open sea, 0 at the shore; ships read the same formula so they really ride it. (3) Flood front: during Rising a foam bore 2-4 m wide runs up channels first, with spray where it meets rocks; during Falling thin streams run back, pools stay 20 s, fish and crabs appear. (4) Wet sand: store the last time each ground cell was under water, dark and shiny for 40 s. (5) Fire, vents and explosions add a cheap mirrored glow strip on the water. (6) Low preset: no ripple pass, same depth colours, because depth is a rule.

**How to go beyond it**

This is where we must beat RA3, because the sea is our whole idea. Set a yearly-trailer standard: the 60 seconds of Rising should be the most beautiful 60 seconds in any RTS. Waves carry floating wreckage and crates; oil slicks burn on the water; strong current lines show which way drifting mines go.

**Needs first:** Measured frame budget on the slowest supported computer

**Sources**

- https://www.videogamer.com/reviews/command-and-conquer-red-alert-3-review/
- https://www.cravingtech.com/command-and-conquer-red-alert-3-review.html
- https://www.newgamenetwork.com/article/138/2/command-conquer-red-alert-3-review/
- https://www.gamingexcellence.com/pc/games/command-and-conquer-red-alert-3/review
- https://www.gamereplays.org/community/Natasha,_Tanya,_Alexis-t348856.html
- https://ramblingsnerd.substack.com/p/command-and-conquer-red-alert-3

## 7. Weapons, projectiles, explosions and wrecks

*Must. Confidence: Medium: RA3 physics evidence is a preview and patch notes.*

**How it works there**

Preview of the base game claims physics-driven base demolition and lasting battle scars as a goal (pre-release, so uncertain for the final game). Infantry play a special death for artillery hits, power plants go dark when sabotaged, disabled empty vehicles can be crushed (patch 1.05 notes, confirmed). A super-reactor death blast destroys everything near it (manual). Bridges can be destroyed by force fire and repaired by engineers on many maps (player reports). NOT FOUND: whether dead vehicles leave wrecks and how long.

**Why it is fun**

Every kill is a small reward for eyes and ears, and the ground keeps the memory of the battle.

**What players disliked**

No strong complaint found in RA3 about explosions. In Company of Heroes 3 players praised brick-level damage but missed tanks breaking through walls.

**What we had on that day**

Billboard particles only: tracers that always cross in 0.16 s whatever the distance (Effects.cs:12, :56-68), muzzle flash, recoil and turret turn (UnitModels.cs Fire), smoke, sparks, dust ring (Effects.cs:103-122), 1,400 particles max. Every weapon looks alike apart from size and colour. Wrecks are drawing only, 9 to 14 s (Battle.cs:693), then sink; scorch marks fade in about 51 s (Trails.cs Fade, 255 steps at 5 per second). No debris pieces. Real fire lights are painted sprites. The design has rich delivery types (docs/object-reference.md:82-96) and wrecks worth 15% salvage (:64).

**What is missing**

Weapon identity, flying debris, wreck as object, secondary explosions, building collapse, death variety.

**What to build**

(1) Draw each delivery type from the reference at its real speed: lance bolt 300-400 m/s bright line; shell 400-600 m/s with shallow arc and glow; rocket 120 m/s with smoke ribbon; torpedo 25 m/s with bubble trail; flame stream; chain arc. Start the hit effect when it lands: the rules must send flight time with the event (World.cs:16 Event has no delay). (2) Three beats for every death: hit flash 0.1 s, burst 0.4 s, then burn. Tank: turret thrown 6-12 m with a fixed curve (not engine physics), 6-10 debris pieces from one shared mesh, 25% chance of a second blast after 0.6-1.5 s. Ship: break in two or roll, 8 s, oil and foam. Hovercraft: spin out. Three variants each, chosen by seed. (3) Wrecks become objects in the rules: block or slow, 15% salvage, stay until taken or for 3 minutes; sunken ones reappear at Ebb covered in weed. (4) Craters and scorch stay for the match on dry ground, washed soft by each Flood. (5) Buildings: 3 damage looks (75, 50, 25%), collapse 2.5 s with dust, leave rubble. (6) Budgets: 60 debris pieces, 8 real lights, 1,400 particles on High; halve per preset. Drop far debris first, never the shot line.

**How to go beyond it**

Let the tide clean and use the battlefield: wrecks shift a few metres with the current, burning oil drifts, craters fill to pools. Beyond All Reason simulates every projectile and is praised for it: allow shells to be blocked by cliffs and large wrecks where the rules say so.

**Needs first:** Weapon table in the rules; Event with impact time

**Sources**

- https://www.gamesradar.com/command-conquer-red-alert-3-first-look/4/
- https://ppmforums.com/topic-21314/red-alert-3-patch-105-released-and-up-for-download/
- https://gamefaqs.gamespot.com/pc/955727-command-and-conquer-red-alert-3-uprising/answers/197873-how-do-you-destroy-a-bridge
- https://www.beyondallreason.info/gameplay
- https://en.wikipedia.org/wiki/Company_of_Heroes_3

## 8. Living scenery, destruction, weather and light

*Should. Confidence: Medium. Absence of weather is 'not found', not proof.*

**How it works there**

Civilian buildings can be garrisoned: protection plus range bonus, occupants leave when the building is badly damaged (manual). Maps are themed places with jokes built in; 28 skirmish maps at launch, 43 later (wiki). Map scripts can change cloud shadow speed (script list, confirmed). NOT FOUND: rain, day-night or gameplay weather in RA3. Bright sunny look is the brand.

**Why it is fun**

The map feels like a real, funny place, and everything you see can be used.

**What players disliked**

Some RA3 fans rejected the cartoon look; reviewers called it 'more cohesive' than earlier games. Consistency won.

**What we had on that day**

Rocks, plants and trees that sway in wind (scenery.gdshader:7-18), one fixed sun at 44 degrees, one sky, no clouds or fog (Terrain.cs:21-41). Scenery never reacts: no crushing, burning or falling (Scenery.cs, no link to rules). Fire light and shadows good on High. Design lists huts, lighthouse, fuel props, fences, bridges (docs/object-reference.md:1139-1157).

**What is missing**

Nothing on the map can be changed by the player; light never changes.

**What to build**

(1) Tanks flatten fences, bushes and small trees (falls away from the tank, 0.7 s); purely drawn, from unit positions. (2) Fire weapons blacken trees and grass within 6 m; tree burns 12 s. (3) Neutral buildings in the rules with garrison, 3 damage looks and rubble. (4) Each map gets one mood: sun angle, sky, fog colour, cloud shadows moving 3 m/s, sea colour. (5) Light follows the tide a little, because the reader's eye should feel the phase: Ebb warm and dry, Flood cooler with stronger sea sparkle and mist near cliffs; change over 20 s, never darker than 85%, never touches team colours. (6) Small life: gulls that fly up from gunfire, crabs at Ebb, fish jumps at Flood, flags and laundry in the wind.

**How to go beyond it**

Storm maps: a front crosses every 2nd Flood, announced 60 s ahead on the tide clock, higher waves, rain on the lens only at close zoom, aircraft slower. Announced and shared like the tide, so it keeps the promise 'not a surprise machine' (docs/game-design.md:48).

**Needs first:** Neutral objects in the rules

**Sources**

- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf
- https://cnc.fandom.com/wiki/Skirmish_maps_(Red_Alert_3)
- https://wu162.github.io/ra3mapwiki/zh/%E8%84%9A%E6%9C%AC%E5%88%97%E8%A1%A8/%E8%84%9A%E6%9C%AC%E5%8A%A8%E4%BD%9C.html
- https://gameinformer.com/games/command__conquer_red_alert_3/b/pc/archive/2009/09/22/review

## 9. Unit animation and idle behaviour

*Should. Confidence: Low to medium for RA3 idle details; high for the AI complaint.*

**How it works there**

Units visibly change form when the ability is used; some infantry and commandos have special moves; infantry killed on a parachute fall down (patch 1.05). Idle units are expected to join nearby fights by stance: guard is the default, attack then return (manual). Detailed idle animation facts: NOT FOUND, so uncertain.

**Why it is fun**

Small acts give each unit a character, so players remember and care for it.

**What players disliked**

Gamers' Temple: idle RA3 units ignored a fight next to them if the attacker stood just out of reach. Our reference already plans calls for help within 30 m (docs/object-reference.md:328); build it.

**What we had on that day**

Turret turn, recoil, spinning fan or radar, tilt on slopes, ship roll, dust and wakes (UnitModels.cs Draw/Fire; Battle.cs:638-654, :716). At rest a tank is perfectly still and its turret returns forward. No infantry yet. Ability change is not visible except a state word (Hud.cs:277): Lock Down does not change the model.

**What is missing**

No idle life, no visible ability state, no infantry animation method.

**What to build**

(1) Ability must change the shape: Lock Down lowers side plates in 0.6 s; Surge lights the fan and lifts the nose; done in the unit shader with one more moving part and a 0-1 value. (2) Idle after 6-14 s, random by unit number: turret looks around 15-40 degrees, hatch opens, crew head appears, antenna sways; ships run up a flag; hovercraft settles on its skirt after 4 s still. (3) Suspension: nose dips when braking (3 degrees, 0.3 s), rocks back on firing. (4) Tracks: scroll texture with ground speed per side. (5) Infantry: baked vertex animation textures, so hundreds stay cheap in one MultiMesh; set per unit: run, idle x3, fire, prone, swim, 3 deaths. (6) Panic play: when Rising starts, idle crews look to the sea.

**How to go beyond it**

Crew celebrate a victory or a rank-up for 1.5 s if no enemy is within 80 m; waving crews on a beached ship.

**Needs first:** Unit shader with extra moving parts

**Sources**

- https://www.gamerstemple.com/game-reviews/pc/1567/command-and-conquer-red-alert-3-review
- https://ppmforums.com/topic-21314/red-alert-3-patch-105-released-and-up-for-download/
- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf

## 10. Unit voices

*Should. Confidence: Medium: exact 57 is one fan wiki.*

**How it works there**

One basic tank has 57 lines in nine situations: built 1, selected 8, move 10, attack 8, ability 5, attack-move 10, in combat 8, retreat 3, under fire 4 (fan wiki, single source; several other lists confirm the retreat, under-fire and selected-in-combat groups for other units). Aircraft add return-to-base and shot-down lines. Reviewers named voices among the best audio.

**Why it is fun**

Voices tell the state without looking, and jokes reward the hundredth click.

**What players disliked**

One actor's forced accent was criticised (Choicest Games). Repetition is the usual danger: 5 select lines will tire in 20 minutes.

**What we had on that day**

63 crew files: 3 unit types x 21 lines (select 5, move 5, attack 5, ability 3, retreat 3): Voices.cs:12-13. Good anti-spam rules (:41-50). Voices are from an AI voice program (README.md Sounds). Missing kinds: built, under fire, in combat, selected while fighting, losing units, annoyed, tide lines per unit.

**What is missing**

About a third of RA3's lines per unit; no situation lines spoken by the unit itself.

**What to build**

Target per unit: built 2, select 6, select while fighting 3, move 7, attack 6, attack-move 4, ability 4, retreat 3, under fire 3, tide fear 3 ('Water at the hatch!'), kill or rank-up 2, clicked too much 3 = 46. Support units 25. Rules: at most one crew voice at a time and one ambient shout each 8 s; under-fire line at most once per squad per 20 s; the click-joke after 6 clicks in 5 s. Unit shouts come from the place in 3D, answers to clicks stay in the middle. Use one accent and one attitude per faction and a radio filter by vehicle.

**How to go beyond it**

Lines that know the clock: a ship at Falling says something different from a ship at Flood. Record real actors before release; AI voices are fine as placeholders and must be named on the shop page if they stay.

**Sources**

- https://wiki.biligame.com/redalert3/%E5%AE%88%E6%8A%A4%E8%80%85%E5%9D%A6%E5%85%8B
- https://www.bilibili.com/read/cv2711234/
- https://www.bilibili.com/read/cv4370635/
- https://cnc.fandom.com/wiki/Guardian_tank
- https://www.choicestgames.com/2009/01/red-alert-3-review.html

## 11. Adaptive music

*Should. Confidence: Medium: system exists for sure, trigger rules are one fan's description.*

**How it works there**

The map script list confirms a 'PathMusic dynamic system' that can be switched on, off, resumed or replaced by a special set per map. A fan forum post says it picks the next short clip by fighting, winning, losing and map, and that a rip holds 1,491 clips (single source, player description). Each faction has its own style. Victory and defeat music at the end of online matches came in patch 1.05.

**Why it is fun**

The music seems to know when your attack begins, so you feel like the hero of a film.

**What players disliked**

One reviewer found RA3's music forgettable, while others loved it, mainly the guitar theme. A strong main tune matters more than the system.

**What we had on that day**

Two moods in battle with 3 tracks each, crossfade 2.2 s, fight starts when heat passes 0.45 and calms below 0.12 after 14 s (Music.cs:10-15, :47-52). Heat comes from shots within 170 m of the view, losses and vents, minus 0.05 a second (Battle.cs:205, :234, :243; Sounds.cs:162-168). Tracks are finished songs by one composer, not layers, so a change is a jump. Design wants three faction themes that layer up with army value (docs/game-design.md:60).

**What is missing**

No layers, no faction sound, no winning/losing or tide state, not on the beat.

**What to build**

Write stems: per faction one 90-120 s loop at one tempo with 4 layers (pulse, bass+drums, melody, full brass/choir), all playing in sync with AudioStreamSynchronized; change volumes at the next bar. States: build (layer 1), tension = enemy seen or army of 20+ supply moving (1-2), fight (1-3), decisive = heat over 0.7 or a command building under attack (all), plus a sad filter when army value falls 40% in 60 s. Keep the current heat number but add fights off screen at 30%. Tide sting: 4-bar bridge at Rising in the key of the music. Until stems exist, cut current tracks at bar lines and mute the ends.

**How to go beyond it**

The tide has its own instrument (deep horns and water percussion) that grows during Rising inside whichever faction theme is playing.

**Needs first:** Composer or stem library

**Sources**

- https://wu162.github.io/ra3mapwiki/zh/%E8%84%9A%E6%9C%AC%E5%88%97%E8%A1%A8/%E8%84%9A%E6%9C%AC%E5%8A%A8%E4%BD%9C.html
- https://c.tieba.baidu.com/f/good?cid=1&ie=utf-8&kw=%E7%BA%A2%E8%AD%A63
- https://www.squareenixmusic.com/reviews/chris/commandconquerred3.shtml
- https://www.gamerstemple.com/game-reviews/pc/1567/command-and-conquer-red-alert-3-review

## 12. Commanders with personality (computer opponents)

*Must. Confidence: High that personalities, clips and complaints exist; medium on who does what.*

**How it works there**

Nine named commanders, three per side, any at four levels: Easy, Medium, Hard, Brutal (skirmish only; the manual says it has better resources). Players describe: one all-air, one early rusher with small harassing robots, one heavy-armour spammer who tops fan tournaments, one navy lover, one transformer specialist, one who waits for the right counter, others balanced. Sources disagree on some. They appear in short filmed clips: ally greeting at the start, enemy when first seen, ally in trouble, taunt when beating you, and a losing speech (triggers taken from a fan project that copies the system, plus wiki quote lists). Ally speech changes from start to near-defeat.

**Why it is fun**

You play against somebody, not something. Players pick a rival, learn the habits and tell stories about them.

**What players disliked**

GameSpot disliked that clips block the minimap. Players called Brutal 'just a cheater': estimates of its extra income range from 50% to 4 times (no official number). Others found all commanders predictable or passive. Keep our promise that only Admiral gets +25% and the menu says so.

**What we had on that day**

Two levels, one brain, no person: Bot.cs:3-88, picks vents only. Difficulty table and three nameless personalities are designed (data/difficulty.csv; docs/object-reference.md:476-482). Opponent is called 'Enemy' (Hud.cs:165).

**What is missing**

Everything human about the opponent.

**What to build**

Make 6 commanders for two factions (9 later). Each is one data row: name, portrait, favourite units (weights), opening, attack times, favourite tide phase, tide tool use, expansion greed, weak point, voice set. First six: Concord air raider, Concord patient admiral, Concord hover pirate; Ironward tank masser who comes every Ebb, Ironward fortress builder with rockets, Ironward early infantry rusher. Weights change what the brain wants, not what it may do. Talk: 25 lines each for start, first contact, first blood, big win, big loss, vent lost, tide turning in my favour, superweapon, near defeat, defeat, victory, ally variants. At most one line per 45 s, portrait 200 x 200 in the alert column at the LEFT, never over the minimap, 3-5 s, setting: portrait+voice / text / off. Start with painted portraits with 3 expressions and moving mouth; no filming needed.

**How to go beyond it**

They speak about the real match: 'You lost nine tanks to the sea. I only lost two.' Give each a visible habit you can scout and punish, and let the results screen show your record against each one (4 wins, 2 losses). Unlock a hard 'nemesis' version after 3 wins.

**Needs first:** Full computer player with economy; Alert column

**Sources**

- https://tvtropes.org/pmwiki/pmwiki.php/Characters/CommandAndConquerRedAlert3
- https://strategywiki.org/wiki/Command_&_Conquer:_Red_Alert_3/Allied_Characters
- https://steamcommunity.com/app/17480/discussions/0/357284131798412536/
- https://www.gamespot.com/reviews/command-and-conquer-red-alert-3-review/1900-6200112/
- https://github.com/YuriPlanet/vera20k/pull/3496
- https://cnc.fandom.com/wiki/Nikolai_Moskvin
- https://gamefaqs.gamespot.com/boards/944928-command-and-conquer-red-alert-3/55933459
- https://www.moddb.com/mods/jonnys-superior-ai

## 13. Skirmish set-up, crates, menus and loading

*Must. Confidence: High for options list; medium for crate and money numbers.*

**How it works there**

Per seat: human or computer, commander, difficulty, faction, team, colour. Match: map, starting money in seven steps from 10,000 to 40,000 by 5,000 (fan wiki; two guides confirm 10,000 and 40,000), random crates on/off. Exactly three crate types: money (+1,000), veterancy (one rank for nearby own ground units) and healing, with side marks so you can read them before taking (two wikis; the amounts are single source). Leftover bad crates exist only in unused files. Up to three computer opponents on the console version; six-player maps on PC. Skirmish can be saved and loaded; autosave in the campaign. Loading screen shows tips; since patch 1.08 also ladder ranks. A game-speed option was not found.

**Why it is fun**

Players build their own evening: a comeback against one hard rival, or a big silly battle with crates.

**What players disliked**

Friends could not play together against computers in custom online matches on console; a reviewer said loading passed too fast to read the tips.

**What we had on that day**

Start screen with 'Easy' and 'Medium' buttons, one map (Main.cs:154-172); random seed from the clock (:121). Text-only loading screen with one line (:131-146). Full lobby is designed: 6 seats, country, colour, tide cycle, starting phase, crates, speed, fog, victory rule (design/screens/F07-SkirmishLobby, F11, F17). Crates designed: 500 BF, rank or repair (docs/object-reference.md:1157). No save game.

**What is missing**

All set-up choices, saving, a front end that sells the world.

**What to build**

MatchSetup record in the rules (map, seed, seats, colours, options), saved as text; every mode, replay and test uses it. Lobby first version: 2 seats, map picture with vents and flood overlay you can scrub, commander, level, colour (8), start brine 3,000/6,000/10,000/20,000, tide 4:00/5:00/6:00, crates, superweapons, speed 0.5-2x. Remember the last set-up; 'Quick battle' starts it in one click. Crates: 3 kinds with clear icons, one every 60-90 s, max 4, never within 60 m of a base, float and drift at Flood; default off, on in party presets. Main menu: a live slow camera over a bay where the tide moves, battle far away. Loading: map painting, both commanders with their records, one tip chosen from what you lost to last time; stay until a key is pressed if a setting says so. Save anywhere against the computer: write MatchSetup + orders, or better a full state copy.

**How to go beyond it**

Set-up cards for the week made from one seed ('High seas, tiny island, triple crates') with a shared best time. Let the player test the tide on the map picture before choosing it.

**Needs first:** MatchSetup record; More than one map

**Sources**

- https://www.trueachievements.com/game/Command-and-Conquer-Red-Alert-3/walkthrough/6
- https://mobile.moegirl.org.cn/zh-tw/%E7%BA%A2%E8%89%B2%E8%AD%A6%E6%88%923/%E6%B8%B8%E6%88%8F%E6%9C%AF%E8%AF%AD
- https://cnc-central.fandom.com/wiki/Crate_(Red_Alert_3)
- https://tcrf.net/Command_&_Conquer:_Red_Alert_3
- https://www.shacknews.com/article/57583/red-alert-3-patch-v108
- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf

## 14. Results, statistics and replays

*Must. Confidence: High for replay controls; medium for the statistics screen.*

**How it works there**

After the match a screen plots statistics over time with tabs, inherited from an earlier EA game (one source, the screen designer's own portfolio). Every match can be saved as a replay: pause (Esc), fast forward (.), free camera or the player's own camera, drawing on the screen, and a commentator mode with live broadcast. Fast-forward button only came in patch 1.08; observer panel in 1.05. No rewind found. Old replays need the old game version (-runver).

**Why it is fun**

You see why you won, learn, and show friends the great moment.

**What players disliked**

RA3 replays froze on 'receiving data' and broke with every patch. Company of Heroes 3 was attacked at launch for no replays, ranks or profiles; players now treat these as basic.

**What we had on that day**

Results screen is one paragraph plus three playtest questions (Main.cs:226-254). Seed and player orders are written to last-match.txt, overwritten each time, and nothing in the game can load it (Main.cs:276-284). A test proves a match can be rebuilt from orders alone (tests/Rules.Tests/MatchTests.cs:23-31), which is the hard part. The score screen design has tabs, a line chart with flood bands and awards (G10-Score).

**What is missing**

No history samples, no graphs, no replay viewer.

**What to build**

(1) Rules record every 5 s per player: army value, income, brine banked, supply, vents held, units lost to enemy and to sea. (2) Results tabs: Summary, Army, Economy, Tide, Awards. Line chart with Flood bands; hover shows numbers; clicking a moment opens the replay there. (3) Three 'turning points' found automatically: largest swing in army value within 60 s, with a small picture. (4) Replay file: version, MatchSetup, ALL orders including computer orders (Match.Log has them; Main.cs:283 drops them), fingerprint every 60 s. (5) Viewer: 1/2/4/8x, pause, player view, fog switch, live production and income panel. (6) Rewind: keep a state copy each 30 s of match time and replay from it; jump back must take under 1 s. (7) Name saves by date, map, opponents; keep the last 50; mark as old if the version differs.

**How to go beyond it**

'Take over here': continue any replay moment as a live match against the computer, as StarCraft II does. Perfect for a lost flood: 'try this Rising again'. Make a 20-second clip of the best moment with one button.

**Needs first:** MatchSetup record; World state copy

**Sources**

- https://www.amped-ux.com/electronic-arts-ux-design.html
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-non-gameplay-tips
- https://gamereplays.org/redalert3/replays.php?game=6&show=faq&tab=popular
- https://www.shacknews.com/article/57583/red-alert-3-patch-v108
- https://news.blizzard.com/en-gb/starcraft2/10054757/new-replay-and-resume-features-coming-in-heart-of-the-swarm
- https://steamcommunity.com/app/1677280/discussions/0/3770113150037898576/

## 15. Tutorial and first hour

*Must. Confidence: High for the hosts and six lessons; four or five lesson names confirmed.*

**How it works there**

Six short lessons hosted by three talking tanks, one from each side, all painted pink during a truce; they tease each other and start fighting after the last lesson. Lessons named in sources: basics (camera, select, attack), building a base, units and abilities, advanced tactics, your co-commander (wiki). Scripts can flash single interface buttons to point at them (script list).

**Why it is fun**

It teaches while being funny, so even experts watch it.

**What players disliked**

Reviewers said newcomers may find RA3 daunting, and the step from Easy to Medium was too large (Armchair General). Check that our Medium wins 40-60% against a player after 3 matches.

**What we had on that day**

A wall of text on the start screen (Main.cs:12-21, :160-164) and a key list when nothing is selected (Hud.cs:269-273). A good first-hour plan exists: three tanks on a sandbar, leave before the flood (docs/game-design.md:221-230).

**What is missing**

No tutorial, no hints in play.

**What to build**

Five lessons of 3-5 minutes, each playable alone and skippable: 1 Leave the sandbar (move, zoom, tide clock); 2 Take the vent (attack-move, groups); 3 Build a harbour (economy, power, tabs); 4 Break the wall twice (fails at Ebb, works at Flood); 5 Orders for pros (Shift queue, reverse, ability, stances). One host character with two rival crews who argue. Method: step list with goal, highlighted control, voice, 'show me' button after 20 s without progress. Skirmish hints: max one each 60 s, each at most twice, only when the mistake happens ('You lost 4 tanks to the sea. Hold V to see it coming'). Track first-match losses to water.

**How to go beyond it**

Wrong is allowed: the first sandbar must drown one tank in a safe, funny way so the rule is felt, not read.

**Needs first:** Mission script system; Hud with addressable buttons

**Sources**

- https://cnc.fandom.com/wiki/Tutorial_(Red_Alert_3)
- https://cnc.fandom.com/wiki/Transcript:Units_%26_Abilities
- https://cnc.fandom.com/wiki/Transcript:Advanced_Tactics
- https://armchairgeneral.com/command-conquer-red-alert-3-pc-game-review.htm
- https://wu162.github.io/ra3mapwiki/zh/%E8%84%9A%E6%9C%AC%E5%88%97%E8%A1%A8/%E8%84%9A%E6%9C%AC%E5%8A%A8%E4%BD%9C.html

## 16. Campaign with a co-commander

*Must. Confidence: High on praise, structure and orders; low on how income is split.*

**How it works there**

27 missions, nine per side, about 30-35 hours for all (two reviews). Every mission is made for two commanders, each with own base and army; a friend joins online, otherwise one of three partners per side plays. Orders to the partner: Strike Target, Take Position (leaves again soon after), Plan Attack (gathers first), Keep Command (cancel, act freely), and a special Co-commander Strike that unlocks mid-mission. Income is shared by both; whether as one purse is uncertain. Filmed briefings with known actors between missions, partner talks during the mission, goals added while you play, map grows after each part, bonus goals. Autosave alone; no saving in console co-op. Difficulty Easy to Hard. One Soviet mission first opens other campaigns only in the expansion.

**Why it is fun**

The most praised feature in almost every review. Two players can split jobs, save each other and laugh. Missions are events in famous places, not just 'kill the base'.

**What players disliked**

Solo partner: 'just so annoyingly dumb', 'fairly brain-dead', four orders cannot replace talk; others said it was so good that it made normal too easy. It built no anti-air and lost its base on Hard. A player resented sharing income. Most missions still ended in 'attack a preset base'. Finding friends was clumsy; no LAN; long multi-part missions restart from zero. The expansion dropped co-op and was marked down for it.

**What we had on that day**

Design only: three campaigns of eight, always two commanders, partner orders 'hold here, strike this, take that vent', briefing and mission screens (docs/game-design.md:203-215; F05, F06). No mission script, no allies: teams are fixed at two sides (Match.cs, _shortWaves[2]; HUD arrays of 2).

**What is missing**

Everything. Rules know only two players and one winner rule.

**What to build**

First: players separate from teams in the rules (6 players, any teams), shared sight and allied targeting. Then a mission script in data: when/if/do with timers, areas, tide phase, deaths, vents; do: add goal, grow map, spawn, message, camera, give units. Partner panel: Strike, Hold here (really stays until cancelled), Together at next Ebb/Flood, Act freely; the same commands for human partners as pings. Partner says what it will do and shows an arrow on the map. Partner strength by difficulty: does 25% of the work on Commander, 40% on Recruit; must never finish a main goal alone. One mission for stage 4: 20-25 minutes, three parts, checkpoint after each, map grows twice, 2 bonus goals visible in a list. Each mission has one tide idea. Briefings: painted stage + 3D table map that shows the tide, 60-90 s, skippable, replayable; film real actors only if the budget is there.

**How to go beyond it**

Co-op tide jobs that need both: one holds the pumps while the other crosses; split tide control. Save and reconnect in co-op from the first day. After the campaign: endless co-op missions with levelled commanders; StarCraft II's developer said its co-op became the single most popular mode.

**Needs first:** More than two players and teams in the rules; Full computer player; Mission scripts

**Sources**

- https://www.gamespot.com/reviews/command-and-conquer-red-alert-3-review/1900-6200112/
- https://cnc.fandom.com/wiki/Transcript:Your_Co-Commander
- https://strategywiki.org/wiki/Command_&_Conquer:_Red_Alert_3/Gameplay
- https://www.newgamenetwork.com/article/138/2/command-conquer-red-alert-3-review/
- https://gameinformer.com/games/command__conquer_red_alert_3/b/pc/archive/2009/09/22/review
- https://espion4ge.wordpress.com/2009/03/12/command-conquer-red-alert-3-an-indepth-review/
- https://www.gamespot.com/articles/starcraft-2-dev-on-the-effects-of-going-free-to-pl/1100-6454663/
- https://darkzero.co.uk/game-reviews/cc-red-alert-3-uprising-pc/

## 17. Challenge mode

*Should. Confidence: High for structure and button; par times differ between PC and console; payout amounts not found.*

**How it works there**

CONFIRMED (manual of the expansion plus guides): 50 scenarios, each with special rules. Circles form the main path (13), triangles are side missions (37) that unlock a unit or superweapon. You start with basic units of all three sides and choose a side each time; each win keeps its unit for ever. A par time per map, examples 7:00, 8:15, 8:45, 9:15, 9:30, 13:30. Usual start 10,000 credits, exceptions 20,000 and 100,000. Quick wins add credits to a stash. The Red Alert button needs a full threat meter and 10,000 in the stash: all units to top rank, up to 50,000 credits available, meter to zero, par time lost, no refund. No saving inside. Twists: dog packs at the start, ice everywhere, tiny ore mines with huge money, opponents grow stronger when bases fall.

**Why it is fun**

15 minutes, one strange rule, one new toy, one clock to beat. It was the most praised part of the expansion.

**What players disliked**

The last-resort button made par impossible, so few used it. The expansion had balance problems and no online play.

**What we had on that day**

Not planned as a mode. The cut list even names co-op challenges as the second thing to drop (docs/game-design.md:327).

**What is missing**

No short-form single-player content between skirmish and campaign.

**What to build**

Add 'Tide Trials': 12 for the first public version, 30 later. One screen map of islands with paths. Each is only a MatchSetup + 1-3 rule changes + target time, so it costs a day, not a month. Ideas: tide every 90 s; permanent flood with one island; no production, 8 tanks and three Ebbs; only salvage income; enemy fleet beached for 90 s, destroy it before Flood; double-size waves of infantry; a wall that opens only at Falling. Medals: win, time, clean (under 3 losses to the sea). Reward: new unit for trials and skirmish 'mixed army' option, colours, commander portraits; never anything that affects ranked. Show target time and the best time of friends.

**How to go beyond it**

Weekly trial from a seed with a world table and downloadable replays of the top 10: replays prove the score because the match can be recomputed.

**Needs first:** Full skirmish; MatchSetup with rule changes; Replays

**Sources**

- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf
- https://steamcommunity.com/sharedfiles/filedetails/?id=2141567165
- https://www.gamereplays.org/redalert3/portals.php?show=page&name=red-alert-3-uprising-commanders-challenge-3
- https://gamefaqs.gamespot.com/pc/955727-command-and-conquer-red-alert-3-uprising/faqs/56245
- https://darkzero.co.uk/game-reviews/cc-red-alert-3-uprising-pc/
- https://primagames.com/gaming/red-alert-3-uprising-pc

## 18. Battle heat that rewards fighting

*Should. Confidence: Medium: one wiki for numbers.*

**How it works there**

The threat meter beside the minimap. SINGLE SOURCE numbers (wiki; idea confirmed by the manual): points = 75% of the value of enemies killed + 300% of the value you lose. Yellow 0-12,499: no bonus, loses 50 a second. Orange 12,500-37,499: +50% rank gain and power points, loses 150 a second. Red to 50,000: +100%, loses 300 a second.

**Why it is fun**

Being in a bloody fight gives you something even when you are losing, so attacking is always tempting and comebacks happen.

**What players disliked**

No strong complaint found; losses counting four times as much can reward careless attacks.

**What we had on that day**

Not in design as a visible meter; doctrine cards charge from damage and vents (docs/game-design.md:168). The sound code already has a 'Heat' 0-1 number used only for music (Sounds.cs:41, :162-168), and it depends on where the camera looks, so rules cannot use it.

**What is missing**

No visible excitement meter, no bonus.

**What to build**

Add Heat per player to the rules in whole numbers with the same shape: value killed x 0.75 + value lost x 2 (lower than RA3's 3, since our armies are smaller), fade in three steps, charge doctrine cards +25% / +50%. Units lost to the sea give nothing, or players would farm it. Show as a glowing wave-shaped meter near the cards. Feed the same number to music, crowd shouts and announcer mood, so everything rises together.

**How to go beyond it**

Phase bonus: heat earned in the first 20 s of a new phase counts +50%, which makes everyone attack with the turn of the tide.

**Needs first:** Unit costs; Doctrine cards

**Sources**

- https://cnc.fandom.com/wiki/Threat_Meter
- https://cdn.akamai.steamstatic.com/steam/apps/24800/manuals/CCRA3UPpcdMANukeng1.pdf

## 19. Multiplayer, ladder and patches

*Later. Confidence: High for patch notes; medium for reasons people left (forum opinions).*

**How it works there**

1v1 and 2v2 automatch, custom rooms, co-op rooms, clans, voice, whispers. First patches: rating starts at 1500, limit on skill difference, choose your 2v2 partner, ladder rank on the loading screen, partners start side by side, leaving no longer saves your record, faction changes blocked in the last second (1.05, 1.08). Capture by engineer became several seconds instead of instant in skirmish and online. Balance 1.08: aircraft weaker and slower (bomber reload 5 to 10 s, fighter speed 250 to 225), weak infantry gun +25%, sea units and turrets retuned. EA's servers ended with GameSpy; fans run C&C Online and RA3BattleNet with 10 placement matches.

**Why it is fun**

Fair, quick matches with a visible climb.

**What players disliked**

Reviewers' top technical complaints: pathfinding and unstable netcode. Matchmaking waits of about 15 minutes in 2009. Copy protection with 5 activations caused anger. A designer said first-pass work shipped as final after at most 18 months, with tests too late to help. 30 frame limit still annoys.

**What we had on that day**

Planned for stage 6 (docs/game-design.md:301). Foundation is excellent: whole-number rules, one seed, equal results on Mac and Linux, orders as records (World.cs:8-14, README.md). Two sides only.

**What is missing**

Network layer, lobby server, accounts, more than two players.

**What to build**

Later stage, but decide now: orders delayed by a fixed 2-3 ticks (100-150 ms) with instant sound and ring so it feels immediate; state fingerprint every 20 ticks; on mismatch save both logs. Co-op against the computer first, ranked after. Rejoin after a lost connection: pause up to 180 s, send state copy + orders. Observer seat with 2 min delay. Let players host a small open server, so the game cannot die with a company. Patch rules: change at most 8 numbers per month, note why in one line, use 200 bot matches per pair and human win rates. Special watch: air, because RA3 had to nerf it at once.

**How to go beyond it**

Watch replays together in sync; ranked map vote; season = one rule twist, not a new unit.

**Needs first:** Players and teams in the rules; Replays; State copy

**Sources**

- https://www.shacknews.com/article/57583/red-alert-3-patch-v108
- https://ppmforums.com/topic-21314/red-alert-3-patch-105-released-and-up-for-download/
- https://en.wikipedia.org/wiki/Command_%26_Conquer:_Red_Alert_3
- https://www.gamereplays.org/redalert3/portals.php?show=news&news_id=633194
- https://ra3battle.net/articles/tutorial
- https://www.gamereplays.org/community/index.php?showtopic=515977
- https://support.saber.games/hc/en/tempest-rising/articles/september-9-2025-patch-notes-13

## 20. What players of 2025-26 expect as normal

*Must. Confidence: High for the named patches; medium for 'expected' as it rests on forums and reviews.*

**How it works there**

RA3 lacks most of this: no Shift queue, no rewind, 30 fps, no active pause, no colour-blind mode found.

**Why it is fun**

These do not make a game great, but missing them makes it feel old in the first ten minutes.

**What players disliked**

Tempest Rising added speed control, active pause, spectators and full rebinding only months after launch because players asked. Company of Heroes 3 launched without replays, profiles and ranked and was punished. RA3's need to babysit each unit's ability is still the main complaint about its pace.

**What we had on that day**

Good: free frame rate, strong graphics menu with automatic measuring (Video.cs, README.md), volume sliders, interface size. Missing in code: key rebinding, subtitles, colour-blind colours, game speed, active pause, save, replay, observer, hold-to-toggle choices. Most are promised for the first playable (docs/game-design.md:279-287).

**What is missing**

About ten standard features.

**What to build**

Definition of done for the first playable: active pause in single-player with orders allowed (Pause key) and speed 0.5, 0.75, 1, 1.25, 1.5, 2x (rules run fixed 20 ticks a second, so only the clock changes in Battle.cs:144-152); rebind everything; subtitles with speaker name; three colour-blind sets; screen shake and flash sliders; save/load; replay; tips off switch; control group bar; repeat-production toggle on each factory; idle-hauler button (N); full 21:9 support. Line-drag formation exists already: spread by role, tanks front, rockets behind, along any curve, not only a straight line.

**How to go beyond it**

Smart defaults that lower clicks: 'keep this group topped up' (new units join), auto-ability per unit with a right-click, and 'pull back when hurt' as a stance. Beyond All Reason is loved for line-drag and area commands: add area salvage (drag a circle, haulers clear it).

**Needs first:** Economy and production

**Sources**

- https://support.saber.games/hc/en/tempest-rising/articles/september-9-2025-patch-notes-13
- https://support.saber.games/hc/en/tempest-rising/articles/june-19-2025-patch-notes-4
- https://steamcommunity.com/app/1677280/discussions/0/3770113150037898576/
- https://help.relic.com/hc/en-us/articles/39307744455571-Company-of-Heroes-3-Patch-Notes-Archive
- https://en.wikipedia.org/wiki/Beyond_All_Reason
- https://www.ageofempires.com/news/age-of-empires-iv-update-17718/
- https://infinitelives.substack.com/p/red-alert-3-makes-a-strong-case-for

## 21. What reviews say to copy and avoid (priority guide)

*Foundation. Confidence: High for scores and themes; several original reviews could not be opened (IGN, GameSpot, Eurogamer base game), so they are read through search excerpts. No Eurogamer score for the base game was found.*

**How it works there**

PC average 82 from 55 critics (48 good, 7 mixed, 0 bad); Steam 84% positive of about 5,800; won the strategy award of its year. IGN 8.2, Game Informer 8.75, PC Gamer 92, DarkZero 7; critics of the expansion lower (IGN 7.5, Eurogamer 6). Praised most: co-op campaign, humour and actors, water, one ability per unit, three truly different sides. Criticised most: pathfinding (above all at the shore), dull partner, close camera, weak order queue, much hand work, unstable online play. Still played for co-op, mods (one total conversion rated 9.5 by 256 votes) and fan servers.

**Why it is fun**

It has a strong personality and never apologises for being silly.

**What players disliked**

See above. A loud group also disliked the cartoon look; reviewers did not.

**What we had on that day**

Tone is designed (docs/game-design.md:52-60) but the running game shows none of it: neutral texts, no characters. Pathfinding is measured: about 5% of unit time stuck in a normal match, 8% in a crowd of 300 (README.md, Known limits).

**What is missing**

Personality, co-op, shore behaviour in crowds.

**What to build**

Order of work for the feel of a top production: (1) shore and crowd movement without jams, target under 2% stuck; (2) HUD with icons, alerts, Shift queue; (3) weapon identity, deaths, wrecks; (4) commanders who talk; (5) flood front and ripples; (6) results + replay; (7) lobby and tutorial; (8) one co-op mission; (9) trials; (10) online. Ship each with a 2-minute video compared side by side with a named reference. Open the data files and maps to modders early: numbers are already in CSV.

**How to go beyond it**

RA3 was hurt by first drafts shipped as final. Keep our gates and give each system a second pass after playtests before adding a new one.

**Sources**

- https://www.metacritic.com/game/command-and-conquer-red-alert-3/critic-reviews/?platform=pc
- https://store.steampowered.com/app/17480/Command_Conquer_Red_Alert_3/
- https://whatoplay.com/games/cnc-red-alert-3/
- https://en.wikipedia.org/wiki/Command_%26_Conquer:_Red_Alert_3_%E2%80%93_Uprising
- https://www.moddb.com/mods/command-and-conquer-generals-evolution/reviews/826615
- https://darkzero.co.uk/game-reviews/command-conquer-red-alert-3-pc/

## Surprises

- Our camera already beats RA3's most repeated complaint: 6 to 1 zoom range against about 1.6 to 1, with nearly the same angle (54 against 52.5 degrees).
- RA3 was criticised for lacking good order queueing, yet we copied its scheme (Alt waypoints and planning mode, no Shift-queue). Copying its keys faithfully means copying a known flaw; add Shift-queue.
- Replays are nearly free for us: a test already rebuilds a match from orders alone. But the game overwrites last-match.txt each time, leaves out the computer's orders, and has no way to load it.
- Co-op, not ladder, is what players loved and still come back for. StarCraft II's production director also called co-op its single most popular mode. Our plan lists co-op challenges as second to be cut and multiplayer as stage 6; consider online co-op before ranked.
- The rules engine knows only two sides (arrays of 2 in Match.cs and Hud.cs). Allies, a co-commander, 3-6 player skirmish and co-op all wait for that change, so do it before the economy grows around it.
- The challenge mode was the most praised part of the expansion and is the cheapest content we could make: a match set-up plus one odd rule and a target time.
- RA3's partner was attacked from both sides: too stupid for some, so helpful that the campaign became too easy for others. It needs a target share of the work, not only 'better AI'.
- The filmed commander clips annoyed GameSpot because they covered the minimap. Portraits must sit elsewhere.
- A single RA3 tank has about 57 voice lines and one side's announcer about 150; we have 21 per unit and 24 for the announcer.
- No reliable technical source on how RA3's water, wrecks or idle animations worked was found; statements about them from memory should not be trusted. No sign of dynamic weather in RA3 was found either, so weather can be our own step beyond.
- The 'Heat' number in our sound code depends on where the camera points, so it cannot be used for rules or fairness; a real one must live in the rules.
- Fan zoom tools show the hidden cost of a higher camera: draw distance had to rise from 1800 to 5760 units. Measure before raising our limit.
