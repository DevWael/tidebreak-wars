# Roadmap: to the level of Red Alert 3 and beyond

Written December 24, 2026. The owner's goal: match the quality of Red Alert 3, then go past it with the one thing only this game has, a sea that moves. The research behind it is in [research](research/). This page decides where the reports disagree, and it replaces the order in "Build plan" of the [game design](game-design.md) until that is updated.

## Decisions

1. **The map starts hidden.** The owner asked for it: at the start you see only the land around your own base, and you find the rest, vents and salvage included, by sending units. (Red Alert 3 skirmishes show the terrain from the start; ours do not.) Ground has three states:
   - **Unexplored:** hidden, on the battlefield and on the minimap. Nothing gives away what is there.
   - **Explored, out of sight:** terrain, water and vents show, dimmed. Enemy units do not. Enemy buildings stay as last seen.
   - **In sight:** everything shows.

   A match option can switch to "map known". The tide clock is always visible: the sea is never a surprise, the enemy is.
2. **The computer plays by the same rule.** It explores, remembers and can be fooled. If a level ever gets help, the menu says so.
3. **High water lifts your eyes.** You see ground at most 3 m above your eye, and your eye is 2 m above the ground or the water you float on. Higher ground is a wall: you see neither what is on it nor what is behind it. At Flood a ship looks over a cliff that a tank never can.
4. **Sight** starts at: Halberd 85 m, Skiff Lancer 100 m, Lamplighter 105 m, scouts about 140 m, engineers and haulers 40 m, base 150 m (95 m in the race for vents, where 150 m would show half of the small map at the start). Bots and playtests decide the final numbers.
   Two more rules: an enemy at the edge of sight stays visible for half a second, and whoever shoots at you shows the place he fired from for 3 seconds, even up on a cliff.
   Hidden ground lies under clouds that drift. They give nothing away: they are drawn without a look at the land below.
   Vents lie in other places in every match, chosen by its seed: sometimes three with one in the middle, sometimes four with nothing in the middle. They come in mirrored pairs, so the way, the ground and the tide are equal for both sides. On natural maps the partner of a place is the one that takes the other side just as long to reach.
5. **Keep today's damage numbers.** The report that asked for 60% more was wrong.
6. **A building is a unit with speed 0** in the rules, and an infantry squad is one unit drawn as three figures.
7. **Our own looks, sounds and stories.** We copy how things work in Red Alert 3, never what they are.
8. **Real countries in two unions,** NATO and the Soviet Union, ten to begin with, each with its own bonus, special unit and weapon of mass destruction. The time is a near future, 2035, in which the Soviet Union never fell: classics, today's weapons and those of the 2030s fight side by side. The design is in [countries.md](countries.md). It replaces the invented factions. Every country can also build the nuclear missile. Before each match the player chooses: all weapons of mass destruction, no nuclear missiles, or none.
9. **Maps look like real land, never like circles.** Coastlines, river mouths, islands, ridges and sandbanks as nature makes them. The best models are places with a real sea that comes and goes: the Wadden Sea, the bay of Mont-Saint-Michel, the Nile delta, the Gulf, the Strait of Malacca. The first one, Wadden Sea, is in the game; the maps of circles are gone.
10. **Every map has several environments that change how you play:** snow, sea ice, swamp, jungle, desert, delta, town, reefs and more, each with clear rules and its own answer to the tide. The plan with ten maps is in [maps.md](maps.md).
11. **The sea and buildings.** High ground is safe and scarce. On lowland and flats a building without sea legs stops during the Flood; legs cost 25% more, take a third more damage and also let it float on deep water. The sea never destroys a building.
12. **An extractor earns 12 brine-fire a second**, pays straight to its owner and holds its vent. Any unit collects salvage that lies dry. The [object reference](object-reference.md#economy-power-and-production) has the numbers.

## How we go beyond it

| Idea | What the player gets |
| --- | --- |
| High water lifts your eyes | The tide opens and closes chances to scout |
| The seabed keeps a record, the sea wipes it | Tracks show who passed and how long ago, until the next Flood |
| "Where can he be now?" | Select an enemy you lost sight of and see how far he can have come, tide included |
| Submarines hide only in deep water (in the game: the Soviet Pike and NATO's Moray) | Hidden attacks at Flood, a hunt before Ebb |
| Money changes hands with the tide | A ship sunk at Flood is salvage for tanks at Ebb |
| "In time for the tide?" | Every order and build button says if it will be ready before the water comes |

## Work, in waves

At most three threads work at once. Every wave ends with something new to play.

| Wave | Threads | What you can play after it |
| --- | --- | --- |
| 0 | Unit AI and four difficulty levels (being finished) | A computer opponent worth fighting |
| 1 | **Hidden map and scouting** · **Foundation** (done: unit catalogue, players, buildings as units, the frame for bases; see [rules](rules.md)) · **Battle screen and orders** | Today's match on a hidden map, with queued orders and proper alerts |
| 2 | **Bases, money and power** · **Build menu** · **Natural maps and environments** (map files, real landscapes, ground that changes how you play) | Build your base and your own army on land that looks real |
| 3 | **Countries and unions** (flags, bonuses, special units, mass destruction) · **Units and abilities** (infantry, engineers, drones, hackers and spies, aircraft, lasers and jamming) · **Computer that builds and scouts** | Full matches, one country against another |
| 4 | **Models and battle look** · **Things to capture on the map** · **Match set-up, commanders, replays** · **The sea and commander powers** | Characters to fight and powers that bend the tide |
| 5 | **Story missions with a partner**, then online play | A campaign, then other people |

After wave 3 we stop and let people play before building more.

On December 25, 2026 the owner chose 24 more things. They are designed and divided among threads in [threads.md](threads.md), which goes before the table above.

## For the thread that makes the computer plan

What the present computer (`Builder.cs`) cannot do, measured on December 24, 2026 on Wadden Sea.

- **Matches between two Admirals that do not end.** 9 of 80 were not over after 45 minutes, on Hard about 1 in 100. That was measured before the Admiral kept a stronger guard and spent what lies idle. Nobody is afraid to attack in them. One side has two to three times the income and attacks at nearly every Ebb, but with 5,000 to 8,000 brine-fire of units at a time. It loses 10,000 to 16,000 in five minutes, the defender a third of that, because he has three or four turrets, repairs, and new units right at the door. So the richer side throws away what it earns and never brings enough at once. What it needs: wait until the army is strong enough for turrets and newcomers together, bring artillery and hackers against turrets first, and take the vents of the enemy instead of his base while that is not possible.
- **Hackers and other lone helpers die on the way.** Three of four are lost, most of them while they walk behind an army that is gone already.
- **What NATO's computer buys on Hard makes no difference.** Without attack drones, laser trucks, frigates, bombers or jammers it wins just as often (200 matches each).

## Who owns which files

| Thread | Owns |
| --- | --- |
| Hidden map | `Vision.cs`, `TeamView.cs`, `Places.cs`, `Whereabouts.cs`, `Bot.Scouting.cs`, `Fog.cs`, the fog and cloud parts of the shaders; small edits where targets are chosen and in `Snapshot.cs` |
| Foundation | Finished |
| Battle screen and build menu | `Battle*.cs`, `Hud.cs`, the panels, `SelfTest.cs` |
| Bases | `Match.Bases.cs`, new files for economy, production and placement, blocked ground, `data/game/`, building models |
| Countries | `Country.cs`, `countries.csv`, `Nations.cs`, `MatchChoice.cs`, `SetupScreen.cs`, new files for paint, flags, powers and weapons of mass destruction |
| Natural maps | `Map.cs`, `MapFile.cs`, `Places.cs`, `data/maps/`, `data/game/ground.csv`, `tools/maps/`, `game/maps/`, `Landscape.cs`, `Terrain.cs`, `Scenery.cs`, `Flora.cs`, `Planting.cs`, `VentModel.cs`, the ground and water shaders |

**Rules for all branches**

- A file has one owner per wave. Ask the owner thread for a change instead of making it.
- Merge small and often, into `main`, and bring `main` into your branch before each pull request.
- [The rules, for whoever builds on them](rules.md) describes units, orders, players and matches in the code.
- Before each merge: rule tests, self-test, the 300-unit crowd test, and for rule changes 200 bot matches with sides swapped.
- Only one branch at a time changes the expected match fingerprint.
- No clocks, no floating point and no unordered loops in `src/Rules`. The same seed and orders must give the same match.
- Update this page when a decision changes or a part is finished.
