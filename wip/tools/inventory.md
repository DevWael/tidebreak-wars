# Inventory: two sides, and side == start place

**Basis.** Line numbers are those of /tmp/claude-0/s/937132378725/scratchpad/base, and all paths below are relative to it. The live repo has moved on: HEAD is 5a3f05f "The size of the grid belongs to the map", and MapCheck.cs plus many tests are being edited. Numbers there will differ.

**How I read it.**
- In full: src/Rules, src/SpeedTest and most of game/.
- By grep, plus the parts that matched: Battle.Orders/Selection/Camera/Input, BaseView, Guide, Hud, Tooltip, HelpScreen, Keys, SettingsScreen/Demo, SpeedTest.cs, Showcase, Screens, Stage, Views, Parade, Portraits, SelfTest*.cs, and all tests except FairTests, MapTests and PlayerTests.
- Nothing was built or run. All failures I predict come from reading.

**Classes.** A = side to list of enemies. B = start place or "turned" flag. C = array of n sides. D = screen. E = computer's reasoning. F = harmless. "F once C" = correct as soon as the array has n entries.

"Turned" = side 1 sees the map rotated 180 degrees (or left/right swapped with Plan.Facing). It only makes tie-breaks and building offsets fair.

---

# src/Rules

**World.cs**
- 20-34: event comments. VentTaken.Other is a side, Captured.Other is a player. F (documentation)
- 52: SearchShare is per side, so total path work per tick grows with sides. C
- 54: MostPlayers = 6. C (8)
- 67: comment "0 or 1". C
- 94: Waiting = _requests[0] + _requests[1]. C
- 102-104: _finders, _searching have two entries. C
- 109: _reservedBy has two. C
- 132: _requests has two. C
- 135: _turn alternates between two. C
- 141-151: default players [0,1]; throws for side > 1 or more than 6 players. C
- 154: two finders share ReservedUntil. C
- 179: crowd aliases [1] = [0]. C
- 198: OpenEyes makes TeamView 0 and 1. C
- 223: FreePlace by team. B
- 230: FaceY from South(team). B
- 260-263: AddInside offset by Team/South. B
- 280, 288, 348, 379: loops over Views. F (already n)
- 375: fingerprint loops side < 2. C
- 376-377: reserved cells hashed as 2:1 bits of two sides. C (keep the 2-side value identical)
- 432: same-team rig. F (own/not own)
- 445-452: IsTrap(team) uses RetreatTime(team). B/A

**World.Orders.cs**
- 228-230: Slot mirrors the formation by Team/South. B
- 319-321, 331, 349: ReservedUntil/_reservedBy[Team]. F once C
- 336-352: FreePlace(team): `team == 1` means search from the Opposite end, and team also picks the reservation list. B + C (needs two parameters)
- 364-366: _searching/_requests[Team]. F once C
- 374-401: for side < 2. C
- 405-407: `_requests[1 - _turn]`, `_turn = 1 - Team`. C (round robin)
- 423, 465, 471: Find/IsSafe with team. B

**World.Mind.cs**
- 32: comment only. F
- 109, 110, 276: own/not own. F
- 185: turn +8 by Team. B
- 190: `Team == 1 && Facing`. B
- 407-412: Shake gives +60 nerve for every loss by another team, even when a third party caused it. F technically (it means "not my team"), but decide the rule

**World.Combat.cs**
- 10-11: LostInBattle, LostToWater are int[2]. C
- 63, 66, 72: Views[Team]. F once C
- 121, 147, 150: same team or not. F
- 153, 231, 254: indexed by Team. F once C
- 256: repair where InBase(Team). B (own and allied starts)

**World.Shots.cs**
- 71: way turned by Team == 0 / Facing. B
- 145, 166, 202, 218: same/other team. F

**World.Bridges.cs / Map.Bridges.cs**
- World.Bridges.cs:58: LostToWater[Team]. F once C
- World.Bridges.cs:95: From/To of the plan. F
- Map.Bridges.cs:4: comment "land of side 0". B (wording)
- Map.Bridges.cs:72: for team < 2 FindRetreatTimes at every bridge change. C/B (cost grows with starts)

**World.Movement.cs**
- 18, 37, 39, 58, 146, 150: IsSafe/IsTrap/FreePlace by Team. B
- 249, 251: own/not own. F
- 271: two units on the same spot are pushed apart by Team == 0. B (with n sides use the slot or player order; two units of sides 1 and 2 would both take the else branch)

**World.Air.cs**
- 16, 61: pad place turned by Team/South. B
- 24, 125: own. F
- 25: fallback Map.Home(Team). B
- 226: index by Team. F once C

**World.Drones.cs**
- 10: _jammers has two lists. C
- 14-15: clears [0] and [1]. C
- 27: F
- 42: IsJammed looks at `_jammers[1 - Team]`. A (any enemy)
- 45: own team only. F
- 50: count [0] + [1]. C
- 57: F once C

**World.Submarines.cs**
- 84: KeepsHidden uses Views[1 - Team].CanSee. A
- 108, 112: DeepPlace uses Opposite by Team. B
- 129, 145: F
- 155: WouldEscape uses Views[1 - Team]. A

**Other World files**
- World.Hackers.cs:30, 74, 87, 109; World.Engineers.cs:16, 22, 39; World.Abilities.cs:25: own/not own. F
- World.Powers.cs:14: F once C
- World.Veterans.cs: nothing.

**PathFinder.cs**
- 32, 69: _mirror = team == 1 (used at 108, 197). B
- 38: ReservedUntil has two. C
- 49-60: `team` means both the reservation list and turned. B + C (split)
- 93, 140, 145: IsSafe(team). B

**Map.cs**
- 13: size limit 320 x 288. Not about sides (other job)
- 35-38: vents and salvage of side 1 counted from the end. B/C
- 51: _retreat = 2 * Lanes. C (by start or by side?)
- 80: _home by start, two each. B
- 90-91: for team < 2. C
- 119-126: Pairs takes only p[0], p[1], reversed. B (new `places` groups)
- 128-133: names [0], [1]. B
- 142 Mirror, 148 Opposite: exist only with two starts. B
- 151: South(side). B
- 154: VentCell(side) = Length-1-vent. B
- 164, 166: Front/Harbour = Starts[team]. B
- 190: ShiftFor(side). B
- 237: IsSafe = `!InBase(1 - team, cell, 14)`. A + B (all enemy starts; decide about empty starts)
- 241: Home index `team * 2`. B
- 244-247: InBase uses Starts[team]. B
- 257-260: RetreatTime index. C
- 385-392: FindRetreatTimes(team). C/B

**MapFile.cs** (Map.Placement.cs: nothing)
- 21-28: StartPlace list. F
- 30-32, 37-41, 43: pairs, Mirror and Facing described for two. B
- 66: size check. Not about sides

**MatchSetup.cs**
- 4, 11, 25, 29: "0 or 1", "1 to 6", First. C
- 35 Duel, 41 Bases: factories for 1v1. C (keep them, add a general one)
- 38: With per player. F
- PlayerSetup has Side but no Start. B (needs Start)

**Match.cs**
- 23-24, 166-173: signed Capture, below 0 = side 0, above = side 1. C (needs capturing side + amount, and a rule for taking from an owner)
- 26-27: Points, VentsTaken are [2]. C
- 43: TurnOf. F
- 62-63: order of the random draws. F (do not change it, or 2-side matches change)
- 90-92: turns over players. F
- 107: Supplied per side. F
- 115: fingerprint of the arrays. C
- 138: Score. F
- 147: Home(side). B
- 155-163: counts blue and red, contested if both. C
- 180-186: leader, goal, winner of two; World.Random(2) on a tie. C
- 190: F
- Vents mode has no elimination at all. Decide the rule

**Match.Bases.cs**
- 165-173, 179, 202: own side. F
- 284-294: HandOver sets Capture to -/+CaptureTime by Team == 0. C

**Match.Production.cs**
- 24-32: StartBases uses `side == 0`, home +/- step for allies on one plateau, ShiftFor, Front(side). B
- 26: only 3 allies fit on one start (0, +18, -18 rows). B
- 54: SupplyLimit = min(120, 360 / players). C (45 each with 8 players: balance)
- 71: vent light Views[Owner]. F once C
- 212: rally offset by Team == 0. B
- 252: F
- 262-276: HandOver to an ally. F, but a player without allies who is out keeps his money, units and vents. Elimination rule needed
- 285-292: FindWinner counts blue/red cores, Random(2). C (last side with a core)
- World capacity 500, _debt 500 and Snapshot 500 are tight for 8 players. C

**Match.Salvage.cs**
- 20: _near is MostPlayers. F
- 50-68: Finder gives -1 when more than one side is there. F

**Match.Powers.cs**
- 97-117, 156-160: per player. F
- 180: reveal light goes only to Views[1 - Team]. A (all other sides)
- 302-310, 323-327, 439-443, 486: skip if Team == side. F (every enemy; note that enemies also shoot down strikes aimed at somebody else)

**Vision.cs, TeamView.cs**
- Vision.cs:48: comment. F
- TeamView.cs:24-25: Fallen lumps all enemies together. E (Bot.GuessTheRest needs it per enemy)
- TeamView.cs:41-42: light at Home(team). B (every start of its players)
- TeamView.cs:47-70, 131, 168, 177, 192-216: own/not own. F

**Crowd.cs** (2-side test tool, may stay)
- 19-22: squad % 2. F while 2-sided
- 34, 41: Home(0), Mirror for side 1. B
- 50: _built[2]. C

**RouteForecast.cs**
- 49, 91, 108, 133, 139: `team` for Find/IsTrap; the screen passes Battle.Player. B
- 145-153: Nearest is not mirrored. F

**Bot.cs** (vents mode)
- 49: Respect applied to Punch[1 - _team]. E
- 65-66: "_mine first, the rest is the enemy's". E
- 70: _habit is one table for one enemy. E
- 92, 156-157: F
- 126-140, 136: Gather(1 - _team). A/E
- 134, 320, 439, 448, 490, 533: InBase(_team). B
- 231: Home(group.Team). B
- 253: Vent(n) = `_team == 0 ? n : Length-1-n`. B
- 256: VentCell. B
- 286: Punch[1 - _team]. E
- 293: lead measured against 1 - _team. E (the best other side)
- 339-341, 346-363: WorstCase plays one enemy reply. E
- 401-408: OwnerAtEnd == 1 - _team; PointsToWin minus the max of two. E
- 418, 517: turned. B
- 472: Home(_team). B

**Bot.Scouting.cs**
- 41: owner == 0 ? -CaptureTime : +CaptureTime. C
- 46-77: GuessTheRest: Supplied, Home, Owner, Team all 1 - _team; Fallen not split. A/E
- 56: Players with Side != _team. F
- 145-146: guess by Length-1-v and Mirror. B (only on 2-start maps)
- 152, 182-183: own corner by _team/South. B

**Forecast.cs**
- 17: measures from VentCell(0) and VentCell(1). B
- 20, 36: _turn * 6 and (... * 3 + ..) * 2 + Team. C/B
- 57-59: turned by team. B
- 117-122: arrays of Most * 2. C
- 125-129: Punch, InHand, Points, Worth are [2]. C
- 136-141, 210-222: `split`: one side's groups, then the other's; shooting only across the split. E/A
- 145, 152: [0] = [1] = 0. C
- 161, 173, 187, 198: InBase/Home/turned by me.Team. B
- 248-266: Hold with blue/red and signed capture. C

**Builder.cs** (bases)
- 87, 90, 95, 417: Turn/MiddleOf/TurnFor/LookAt. B
- 151, 499, 655, 773: Front/Harbour(_side). B
- 187, 195-196, 561, 614-632, 670-676: own or any enemy. F
- 207, 246-254: Feared sums all enemies. E
- 267: rally via Turn. B
- 289-305: Consider sums all enemies. E (chosen target or nearest threat)
- 447, 459: enemyHome = Mirror(Base). E/B
- 517-525: Enemies() = any other team. F, E for the choice
- 604: IsNear compares with Home(1 - _side). A/B
- 726-727: needed strength from Feared of all. E
- 743-767: Target = nearest enemy building. E
- 762: Owner != 1 - _side. A (any enemy, but not -1)
- 766: fallback Home(1 - _side). E/B (an enemy still alive)
- 777, 790: `_side == 1`. B

**Builder.Hackers.cs**
- 37, 46: any enemy. F
- 48, 61, 64: IsNear, Front(_side). B

**Builder.Sea.cs**
- 16, 64-73: F
- 62: Harbour(_side). B
- 114, 121: Turn. B

**PowerMind.cs**
- 44, 262-274: F
- 116-127: _known holds all enemies together. E (prefer the leader or the war target)
- 266: ignores only its own swarm, not an ally's. F for n (existing flaw with allies)

**Places.cs** (vents of the race)
- 5-7, 27: _time[2,4]. C (by start)
- 37-48: Home(side). B
- 80: ToDry = min of 0 and 1. B
- 87-100: Difference of two times. C/B (spread over all starts)
- 105-117: Partner by Mirror. B
- 127-142: Pair, ordered by Home(0). B (groups of n)
- 149-161: Seabed from Home(0), side < 2. C/B
- 190-205: pairs + middle, Mirror(middle), reversed order. B
- 218-224: Middle uses Difference(cell, cell). B

**Nothing found (F):** Whereabouts, Tide, Catalogue, Country, Weapon, Numbers, Power.cs.

---

# src/SpeedTest

**Program.cs** (a 1v1 tool; F while it stays so)
- 7-20: docs. F
- 99-136: Duels of two. F
- 141-157: War uses i % 2. C if wanted
- 169-193 (185-188): Play/Ladder with 1 - side. F
- 207-226: Scripts with 1 - me. F
- 231-251: Score(0) - Score(1), blue wins, Points.Max/Min. C/F
- 253-309: Bases, blue/red wins; "br"[o] at 305 throws at o >= 2. C
- 326-372: Countries [.., 2, ..], 1 - side. C/F
- 392-422: Powers other = 1 - me; 399 Home(me). A/B
- 437-468: Sides [2], Players[t] indexed by side (player == side). C

**MapCheck.cs** (being edited in the live repo)
- 35-53: side < 2, enemy = 1 - side. B/C (all starts, neighbours)
- 56: first half of the vents belongs to side 0. B
- 70-74: Difference with Length-1-v. B
- 76-77, 180-191: Alike/Mirror. B (only 2-start maps)
- 85-107: first side's wins against half. C (expect 1/n per start)
- 158-177: Targets: vents halved by side, Home/Front(1 - side). A/B

**Growth.cs**
- 207, 220-227, 233-238: side < 2, Players[side], vents-1-v. C/B

---

# game

**Battle.cs**
- 15: const Player = 0, used as player AND as side everywhere. D (basic, see trickiest 7)
- 49-52: EnemyNation = Players[1], EnemyName. D
- 54, 58: Level = the first enemy's level. D
- 62: Paint.Choose. F
- 112: StartView looks from Home(0) to Home(1). B/A
- 127: text "the enemy". D
- 194-199: team < 2, "The enemy needs only ...". C/D
- 201: F while the player's side is 0
- 207: Winner == Player. D (compare with the player's side)

**Battle.Orders.cs**
- 61, 86, 90: own or not. F while the player's side is 0
- 110: player number. F
- 142: right-click looks for `UnitAt(screen, 1 - Player)`. A (IMPORTANT: units of sides 2-7 cannot be targeted by a normal right-click; UnitAt needs a predicate "enemy")

**Battle.Selection.cs**
- 64-72: UnitAt(team) filters one team. A (goes with Orders:142)

**Battle.Powers.cs**
- 78: a line without an end points at Home(1 - Player). A/B (nearest living enemy)
- 88: own strike by player. F
- 128-134: FirstOrDefault(p => p.Team != Player): only the first enemy power is announced; one _minuteTold for all. A/D
- 141: ours = SideOf == Player, so an ally's weapon says "Your strike"/"Choose a target". D
- 147, 152-153, 158, 165: "The enemy has built / can strike / strikes here / strike was stopped". D (name the player)

**Battle.Drawing.cs**
- 10, 97-127: wrecks carry team and player. F
- 177: SideLight[Ours ? 0 : 1]. D
- 211: red outline if Team != Player. D (ally versus enemy)
- 286, 314: Paint.Of(team, player). D (see Paint)
- 335: vent shows signed capture. C/D
- 374: missiles by Team. D

**Battle.Events.cs**
- 53, 135, 162, 184-185: Team == Player, so an ally's units count as own. D
- 82: shot colour team == 0. D
- 189, 196, 201, 209: player number. F
- 208-213: Captured by somebody else is always told as "building lost". D (wrong when an enemy takes another enemy's, or an ally is involved)
- 237-244: VentTaken by anybody else = "The enemy took"/lost, even from a third side or from nobody. D

**Battle.Bases.cs**
- 117: Ghost(..., Player) sets the heading. B
- 184-185 and the rest: player number. F

**Snapshot.cs**
- 39: Capacity 500. C
- 70: Score, Army, LostInBattle, LostToWater, VentsTaken [2]. C
- 108, 276: Views[Battle.Player]. B/D (the player's side)
- 132: Army[Team]. F once C
- 151, 215, 222, 228: F
- 153: Exposed uses Views[1 - Team]. A
- 178: Capture from Owner * 2 - 1. C
- 188-194: team < 2. C
- 199-209: Hacks.Ours. D

**Colours and models**
- Paint.cs:10: _country MostPlayers. C
- Paint.cs:21: Wear uses player 0. F
- Paint.cs:25: TeamColour[team], A = 2 * country + team. D (the last bit must become "enemy")
- Look.cs:11: TeamColour has two. D
- UnitModels.cs:13, 15: TeamColour, SideLight have two. D
- UnitModels.cs:28, 51, 59: House. F
- MissileModels.cs:58: team == 0 colour. D
- BuildingModels.cs:116-138: Draw takes heading and paint from team. B/D
- BuildingModels.cs:196-199, 211: HeadingOf: team == 0 ? 0 : Pi. B
- MissileStrike.cs:52, RocketStrike.cs:36, WaveStrike.cs:51: HeadingOf(strike.Team). B (heading of the building itself)

**Score, vents, panels**
- Course.cs:9, 13, 20-21: Own/Enemy, MostVents(side), Players[side].Earned (player == side), owner 0/1. C/D
- ScorePanel.cs:20-37: YOU/ENEMY, two rows, height 122. C/D
- NationPanel.cs:12-26: two flags, "red with dark bars". D
- VentModel.cs:48-59: SideLight[capture < 0 ? 0 : 1], [owner]. C/D
- VentLabels.cs:25-29, 48: owner colour, sign of capture, "The enemy is taking it"; bar grows from the middle to two sides. C/D
- ResourcePanel.cs:33: "For both sides". D
- PowerPanel.cs:31-42: all weapons of all players in one centred row, no wrapping. D (too wide with 8)
- PowerPanel.cs:52-53: own by player, colour TeamColour[Team]. D (an ally's READY weapon is Danger red)
- PowerPanel.cs:67-68: "The enemy ..." for everybody else, also allies. D
- PowerPanel.cs:104-115: Inside(own) = Team == Player. D (allies count as yours: fine, if intended)
- PowerPanel.cs Escape texts "the enemy leads them/it". D
- Minimap.cs:103, 159: crowds by team. F
- Minimap.cs:105: Mine. D
- Minimap.cs:135, 153-154, 169: TeamColour[owner/team], diamond = team != Player. D
- UnitBars.cs:104-105, 121: not Player = Danger. D
- UnitBars.cs:127: EnemyNation for any enemy, TeamColour[1]. D (nation of the owner)
- UnitBars.cs:144-160: TeamColour[team], diamond. D
- SelectionPanel.cs:154: "The enemy has found it". D; 147-195, 284: player number. F
- Alerts.cs:7: EnemyPower. D; 116: own team. F
- Alerts.cs:148-160: "The enemy ...". D
- Alerts.cs:156: Owner == 1 - Player, "the enemy holds it". A/D
- Alerts.cs:188: InBase(Player)/InBase(1 - Player), "at the enemy base". A/B
- Routes.cs:25, 69, 82: passes Battle.Player as team. B
- Guide.cs:113, 123: vent Owner == Battle.Player. F while the player's side is 0; 70: "find the enemy". D
- BaseView.cs, BuildMenu.cs, PlacementView.cs, PointerAdvice.cs:40/108, TideClock.cs:30/39, Portraits.cs:124: player number. F
- Fog.cs, AlertList.cs: F

**Screens and menus**
- MatchScreens.cs:35: "Same sides". D
- MatchScreens.cs:43-49: two flags "vs". D
- MatchScreens.cs:52-54: owner == 1 is the enemy's. C/D
- MatchScreens.cs:56-58: one computer level. D
- MatchScreens.cs:132, 141, 262: won, banner own/enemy, winner's flag. D
- MatchScreens.cs:149-161: lines of Players[0]/[1]. C/D
- MatchScreens.cs:196-208: two bars. D
- MatchScreens.cs:219-237: Reason/Tip, "the enemy", LostToWater[1]. C/D
- MatchScreens.cs:297-335: chart with two lines. C/D
- Main.cs:134-136: Duel with levels. F (development)
- Main.cs:179: "Calling both armies". D
- Main.cs:331-338: facts [0]/[1], Bots[0]. C/D
- Main.cs:348: Harder raises one level. D
- Main.cs:367-369: saves only the player's orders. F
- LoadingScreen.cs:43-50: two AddSide, "VS", Players[1].Computer. D
- LoadingScreen.cs:87-89: "both sides". D
- MatchChoice.cs:9-51: one Enemy, one Level, With(two countries), Someone. C/D
- MatchChoice.cs:74-80: match.cfg with one enemy. C (old files must still load)
- SetupScreen.cs:25-39: texts. D
- SetupScreen.cs:84, 113-142: TeamColour[0]/[1], one opponent panel. D
- SetupScreen.cs:177-189: "both sides", "the enemy's". D
- SetupScreen.cs:249-250: legend You/The computer. D
- SetupScreen.cs:294-303: "against". D
- SetupScreen.cs:408-420: MapMarks side < 2, Starts[side]. B/C/D
- HomeScreen.cs:34, 39: text. D
- HelpScreen.cs:17, 58, 70, 77: "destroy the enemy", "first side to 1,000". D (only 17 and 70 need new words)
- Keys.cs:74, 75, 83: "towards the enemy", "an enemy". F (still true)

**Shaders and scenes**
- paint.gdshaderinc:2-5: COLOR.a = 2 * country + 1. D (one bit "enemy" is enough, colour comes from RGB)
- paint.gdshaderinc:51-56: side_mark bars for enemies. D
- unit.gdshader:19, 45, 117, 126-154: enemy 0/1: own white hull with colour, enemy whole hull in "red". D (allies, contrast of 8 colours; line 117 dissolves only enemies: correct)
- building.gdshader:15, 33, 68-83: the same. D
- vent_ring.gdshader:5-15: one colour + taken 0..1. F (n sides work when given the colour)
- legs.gdshader: colour passed in. F
- beam, ghost, ring, spot, fog, clouds, water, ground, effect, flag, rain, shaft, wave, scenery shaders; Main.tscn, SpeedTest.tscn: F

**Development tools in game/** (all 1v1 by design, F while Duel/Bases stay)
- Showcase.cs:133-144, 166; Screens.cs:51-188: sides 0/1, Home(1). F
- Stage.cs:31, 48-53: two countries, player < 2, attacks each other. F
- SpeedTest.cs:216-239: n % 2, player < 2. F
- Views.cs:22, 55: Medium against Medium, half map each. F
- Parade.cs:43-57: team 0/1 = own/enemy. D (add the other colours)

**Nothing found (F):** Sounds, Voices, Music, Scenery, Terrain, Landscape, Trails, Pontoons, StrikeView and the other strikes, Effects, Flags, OrderBook, OrderLines, GroupBar, Graphics, Video, Settings*, Icons, Cursors, BridgeView, Battle.Camera, Hud, Tooltip, MatchControls.

---

# Tests that need adapting

If the 2-start behaviour stays bit-identical and Duel/Bases/`Capture` keep their meaning, most tests only need signatures changed.

**Need changing or an n-start partner (tests/Rules.Tests)**
- FairTests.cs:20-50 Compare: 1 - Team, 1 - p, half turn. Keep it for 2 starts: it is the best guard for this refactoring. Rotational maps with n starts need their own version
- FairTests.cs:53-61: loops over ALL maps with map.Mirror and ShiftFor(.., 1). Breaks as soon as a map with more than 2 starts is in MapFile.All
- FairTests.cs:69-92: side < 2, VentCell(side), Forecast.Worth[side], OwnerAtEnd
- FairTests.cs:105-119, 128-141: drawn[Length-1-n], TimeTo(0/1), half the vents
- FairTests.cs:144-164: int[2], side < 2, first half of the vents, over all playable maps
- FairTests.cs:167-180: Nile Delta, Mirror. Fine while two starts
- FairTests.cs:183-200: two units. Fine
- MapTests.cs:16-28: side < 2, Home/Front/Harbour, over all playable maps. Loop over starts
- MapTests.cs:31-42: 3 to 4 vents, Difference with Length-1-n. Needs another rule for n starts
- MapTests.cs:54-69: Duel/Bases on every map. Should fill all starts
- PlacesTests.cs:13-26: reversed order and half turn, 3 to 4 vents (practice map). Fine if 2-start stays
- PlayerTests.cs:98-110: Capture, Points, VentsTaken as int[] in the fingerprint. Changes with the shape of Capture
- PlayerTests.cs:112-124, 127-140: 2v1 and 3v3 on one map with two starts. Needs the shared-start case to stay; add 8 players and 3+ sides
- EconomyTests.cs:171: writes Capture[vent] = -CaptureTime
- EconomyTests.cs:39, 223, 439-446, 612-630: two players, or two allies on one start. Fine; add "out without an ally"
- BuildingTests.cs:270: `side == 0 ? .. : Mirror`. Fine with 2 starts
- VisionTests.cs:95-106: Mirror geometry. Fine
- VisionTests.cs:197-208: teams 0 and 1, Home(1 - team). Add n sides
- VisionTests.cs:215 on: TeamViews of a two-side crowd, under 2 ms. Measure with 8 views
- HiddenTests.cs:206-227: VentCell(1, v). Signature
- SubmarineTests.cs:28: Views[1 - Team]. Fine; add "seen by a third side"
- SubmarineTests.cs:243, 261: Harbour(0/1). Signature
- BotTests.cs:69, 74, 119: InBase(0, ..). Signature
- BotTests.cs:134-146: one Respect. Becomes per enemy
- BotTests.cs:150-160: winners[2]. Fine
- BridgeTests, IceTests, MindTests:206, MatchTests:101, QueueTests:145, RouteForecastTests, QuicksandTests, RulesTests:38-40: Find(0, ..), IsSafe(0, ..), Home(0/1). Signatures only
- Today.cs:13-18: Home(team), InBase(team), Mirror, Duel, Bases. The one place that shields most tests: keep these helpers
- DroneTests, HackerTests, PowerTests, PowerMindTests, NationalWeaponTests, SpecialUnitTests, AirTests, BuilderTests, WeaponTests:103-108, CountryTests, EngineerTests: sides 0 and 1 as plain opponents. Fine as they are; new cases wanted for jamming, reveal light and hidden boats with a third side

**game/SelfTest.cs**
- 102-103: 21 enemies, Army[1] == 0, Home(1). Fine for 1v1
- 142-147: MatchChoice.Enemy, SetEnemy, match.cfg "enemy", Players[1]; "chance picks an enemy of the other union". Changes with MatchChoice
- 589: Owner == Battle.Player. Fine
- 646-737: Views[1], Home(1), Player == 1. Fine
- 752: SetEnemy. Changes with MatchChoice
- 852: Winner == 1. Fine
- SetupScreen and results checks (326-335): buttons found by text; check them again after the layout change

**game/SelfTest.Units.cs**
- 13: SetEnemy("germany"). Changes with MatchChoice
- 83-171: puts things for player 1. Fine

---

# The ten trickiest spots

1. **Signed Capture** (Match.cs:166-173, Match.Bases.cs:284-294, Forecast.cs:248-266, Bot.Scouting.cs:41, Snapshot.cs:178, VentModel, VentLabels:48, EconomyTests:171). One number holds side and progress. The data, the rule for three parties and the drawing must change together, and 2-side results must stay the same.
2. **`team` with two meanings** in FreePlace, PathFinder, Slot and DeepPlace: reservation list of the side, and "turned". Any side other than 1 silently counts as not turned. It needs two parameters, turned per start.
3. **Map.IsSafe and _retreat** (Map.cs:51, 237, 257, 385; Map.Bridges.cs:72). `InBase(1 - team)` must become all enemy starts, and depends on who sits where, which Map does not know today. Tables grow with n and are recomputed at every bridge change.
4. **Forecast `split` and the Bot's single enemy** (Forecast.cs:117-222; Bot.cs:49, 70, 286, 293, 339-363, 401-408; Fallen in TeamView). The whole search assumes two players with opposite interests. Either lump the enemies together or choose one: a design decision, not a rename.
5. **Places** (105-224). Fair pairs become fair groups of n. Without Mirror there is no partner cell, and "difference" becomes the spread over all starts. The Length-1-n order is relied on in Map, Bot, MapCheck, FairTests and MapTests.
6. **End of the match** (Match.cs:180-186, Match.Production.cs:262-292). FindWinner, Random(2), a player who is out without an ally, and the human being out while others go on. MatchScreens and SelfTest only know Winner == Player or not.
7. **Battle.Player as player and side** (Battle.cs:15). It is correct by luck while the human is player 0 on side 0. With allies, "mine" and "my side" must be separated in alerts, results, powers and selection. Battle.Orders.cs:142 is the worst: only side 1 can be right-clicked.
8. **Paint.Of: A = 2 * country + team** (Paint.cs:25). Team 2 becomes the next country's paint and team 3 its enemy form, with no error (once TeamColour has more than two entries). The bit must mean "enemy of the viewer".
9. **Views[1 - Team] and its relatives** (Drones:42, Submarines:84/155, Match.Powers:180, Snapshot:153). For side 2 and up the index is negative and crashes; for sides 0 and 1 it quietly ignores the third side.
10. **StartBases with a separate start** (Match.Production.cs:24-32, Map.ShiftFor, BuildingModels.HeadingOf, World.Air pads, AddInside). The rules (turned footprint) and the screen (heading) must agree per start. The ally step applies only on a shared start and fits three at most.

**Also watch:** the 500-slot capacity against 8 players; path-search work per side (World.cs:52); Builder.Feared/Consider adding up all enemies, which would make the computer timid; and the order of random draws in Match.cs:62-63 plus the fingerprint at World.cs:375-377, which decide whether old 2-side matches replay unchanged.
