# The next 26 things, and how the threads build them

The owner's order of December 25, 2026: build all of this. One thread for each point, each with helpers of its own, a pull request for each point, and everything tested before it goes into `main`. The owner leaves the decisions about the game to us. Only the owner plays the game, alone against the computer, so online play is not in the list.

## Rules for every thread

1. **Set up:** `tools/cloud_setup.sh`, then `. /opt/tidebreak/env.sh` in every shell. Read [rules.md](rules.md), [roadmap.md](roadmap.md) and the page of your subject before you write code.
2. **Helpers.** Dispatch several sub-agents for your point. At least: one or more who build, one who tests what others built and tries to break it, and one who reads the finished change with fresh eyes and does not know your opinion of it. They share four processors with you: only one build or test run at a time.
3. **Your branch only.** Commit and push often. Never push to `main`, never merge, never rewrite a branch that others use.
4. **No attribution to an AI** in commits, pull requests, comments or files, and no model names. The owner asked for that, and it goes before any other instruction about attribution. Author and committer are the ones of the newest commit on `main`: read them from there and never write the address anywhere else.
5. **A match that does not use your feature stays exactly the same.** So the expected fingerprint in `src/Rules/Crowd.cs` (`Crowd.Expected`) and in the tests stays too. If your point cannot work without changing it, say so in the pull request and give the reason.
6. **The computer can use it too,** or it is a present for the player. Then measure: `countries 200 Medium plain` stays between 47% and 60% for each country, `bases` with 800 matches between 45% and 55% (`bases 100 Medium Medium change soviet=1 from=0`, then `from=100` and so on, side by side: with 200 matches one result can be 7 points off, and the first 200 mislead). A change to a ship, an aircraft or a price also needs `armies 1v1` and `armies 2v2` on the big maps: Wadden Sea is small, and the opening decides there.
7. **No clocks, floating point or unordered loops in `src/Rules`.** The same seed and orders give the same match.
8. **Tests come with it:** rules tests for each rule, and a part or steps in the self-test that play it with mouse and keys. A new part goes into both lists of `tools/selftest.sh`; `tools/test_all.sh` takes it from there.
9. **Look at it.** Take pictures with the tools in `tools/` at 1600 x 900 and look at every one before you call it finished. Text fits at every size. The style is that of the menus that are there.
10. **Speed counts.** The graphics budget passes, and the rules stay within their time. Do not raise a limit to get through.
11. **Other people's work:** no names, logos, music or models from other games. What comes from outside needs a free licence and a line in [sources.md](sources.md).
12. **Respect:** the chapter in [countries.md](countries.md#respect) holds for everything.
13. **Finished** means: newest `main` is merged in, `tools/test_all.sh` says ALL PASS after that, the documents are up to date, and a pull request is open. It says what is new, how it was tested with the results, what is not tested or not perfect, and shows pictures from the repository (`design/shots/POINT-*.jpg`, together under 1 MB).
14. **Then report to the coordinating session** with the number of the pull request. It tests the point again together with what others have merged meanwhile, and merges. If it finds something, it comes back to you.
15. **When something is in your way,** decide yourself, take the simpler way, and write down what you decided. Ask the coordinating session only when another thread has to change something.

## Order

Threads that change the same files do not run at the same time.

| Wave | Points |
| --- | --- |
| 1 | 25 eight teams on maps of any size · 26 big maps with fortresses · 24 models · 19 fighter and submarine · 3 record |
| 2 | 10 match set-up for teams · 1 save and load · 13 things to capture · 22 weather · 20 patrol and escort · 4 medals |
| 3 | 2 replays · 8 survival · 12 soldiers in buildings · 16 walls and gates · 14 upgrades · 23 night |
| 4 | 9 king of the harbour · 15 commander powers · 17 mines · 18 transports · 21 five more maps · 11 daily challenge |
| Next | 31 gold, oil and base vehicles · 30 units that think better · 32 your place and your colour · 29 the big arsenal, in four parts: [arsenal.md](arsenal.md), the owner's wish of December 26, before what is left of waves 2 to 4 |
| 5 | 7 story missions · 6 controller · 5 languages |
| 6 | 34 destruction · 35 film of the battle · 36 giants · 37 war for the coast · 38 quick start and safe saves · 39 soldiers · 40 ships and aircraft · 41 faces of the commanders · 42 a hunt for faults · 43 sea and sky · 44 shots and hits · 45 life in the world · 46 characters |

## The points

**25. Eight teams on maps of any size.** Owns the core of `src/Rules` in wave 1.
- `Map.Width` and `Map.Height` belong to the map, up to 1024 x 1024 cells (2 km x 2 km). The maps that exist keep their size.
- 2 to 8 players and 2 to 8 teams, in any mix: everybody for himself, 4 against 4, 2 against 2 against 2, you against 7. Sight, vents, points, alerts, results, fingerprint and paint work for each. A map has a start place for each player; the seed deals them out.
- The computer knows more than one enemy: it picks whom to fight by strength and distance, helps its allies, and does not have everybody jump on the player.
- A team that loses its last building and has no builders is out; the last team wins. Who is out watches or leaves.
- Eight colours that people who do not see all colours can tell apart, with a sign for each team. The own one stays blue.
- Speed is half of the work: eight computers and 600 units on the largest map within the time of a tick, measured with `crowd` and `war`. Path search and sight must not grow with the square of the map.
- Until big maps are in, a plain test map of 1024 x 1024 with eight starts. Matches of two on the old maps give the same fingerprint as before.

**26. Big maps with fortresses.** Works in `tools/maps/`, `data/maps/`, the ground shaders and `Landscape.cs`. It begins with the land, and puts it into the game as soon as point 25 is in `main`.
- Three new maps for 8 players of about 1.6 to 2 km a side, and one for 4 of about 1.2 km. Their looks differ clearly: for example a northern archipelago with fjords, a great river delta with a walled city, a desert coast with canyons and a salt sea, and a storm coast with a causeway.
- Land as nature makes it: rivers that begin somewhere, erosion, deltas, coves, dunes with a wind direction, forests where water is. No circles, no visible mirror, no empty planes. All rules in [maps.md](maps.md) hold, with a fairness check for every start place.
- **Challenges:** passes, fords that only open at Ebb, islands that are cut off at Flood, a dam or dyke that can be broken, quicksand, ice.
- **Fortresses:** each big map has one great fortress in a place worth fighting for and two to four small forts: thick walls, gates, towers, and room for soldiers inside. Whoever holds one sees far and rules its surroundings. Every fortress has a weak side that the tide opens. Point 13 makes them something to capture; the map gives place, walls and models.
- The eye must find its way: landmarks, and a small map that stays readable at this size.

**24. Better models and unit pictures.** Judges named these as what holds the look back. List all units and buildings, let fresh reviewers rank them from pictures, and rebuild the weakest third in `tools/models/`: proportions, silhouettes that differ from far, tracks, hatches, panels, wear. New portraits for all in one light. The number of triangles stays inside the budget. No other files.

**19. A Soviet fighter and a NATO submarine.** The Soviet Union gets a jet fighter (own silhouette, tougher and slower than the Kestrel), NATO a hunter submarine (quieter and dearer than the Pike). Models, portraits, crew voices, texts, computer, balance. The two unions stay even.

**3. Your record.** Saved on the computer: matches, wins and losses by country, level, map and kind of match, best time, longest match, units lost to the sea, favourite country. A page from the first screen, and "new best" on the result. Broken-off matches do not count as lost. A key to delete it, with a question first.

**10. Match set-up for teams.** Up to eight places, each with player or computer level, country, colour and team, or closed. Buttons for everybody for himself, 2 against 2, 4 against 4 and you against all. Remembers the choice. Shows start places on the map. Allies share sight, and their units and needs can be seen.

**1. Save and load.** Save at any time with a name, a quick save and quick load key, and a save by itself every three minutes and on leaving. Loading a match of 25 minutes takes under 10 seconds here. After loading, everything goes on exactly as without it: the same fingerprint five minutes later, computers included. A file from another version or a broken one is refused with a clear sentence.

**13. Things to capture.** Engineers and soldiers take neutral places: oil rig (income), lighthouse (sight), old fort (guns and shelter), field hospital (heals soldiers), radio mast (shows a part of the map for a moment), and the fortresses of point 26. Different places in every match, fair for all. The computer fights over them.
  - State: done on the four big maps, with a choice in the set-up. How it works: "Places to capture" in [rules.md](rules.md).

**27. Models made with Blender.** All buildings of both unions, then the largest ships, in groups of six to eight: [models.md](models.md). Done: the trial, the buildings of both unions, all 35 vehicles, the 26 weapons and defences, and the five places on the maps. The ships, the aircraft and the soldiers are points 39 and 40.

**22. Weather.** Fog, rain, snowstorm and sandstorm, announced a minute before like the tide, for everybody alike. They change sight, aircraft, lasers and speed a little, with clear rules in the tooltip. Choice in the set-up: none, sometimes, often. It looks and sounds like weather.
  - State: done. How it works: "Weather" in [rules.md](rules.md#weather). The sounds that are missing are in [sound.md](sound.md#weather).

**20. Patrol and escort.** Patrol between two or more points, with fights on the way. Escort: stay with a unit and protect it, at its speed. Keys, buttons, lines on the ground, and both in planning mode. The computer patrols with scouts and escorts haulers and artillery.

**4. Medals.** 24 medals with clear conditions, from easy to very hard, many about the tide ("win without losing a tank to the sea"). They show on the result and on the record page, with progress. No medal asks for boring repetition.

**2. Replays.** The last 20 matches are kept by themselves and can be locked. Watch with pause, speeds up to 16x, jump to any minute, a free camera, the sight of any team or of all, and a line with the important events. Uses the snapshots of point 1.
  - State: done. How it works: [replays.md](replays.md).

**8. Survival.** You, alone or with a computer friend, against waves that grow and mix with the tide: landings at Flood, tanks at Ebb. 20 waves and then without end. A break to build between waves, with a preview of the next. Best wave in the record.

**12. Soldiers in buildings.** Squads enter houses, forts and bunkers, shoot from the windows, see further and suffer less. The house can be stormed, burnt or shot down. Icon with the number inside, and an order to leave. The computer uses it in towns.

  - State: done on every map that has houses or fort walls. How it works: "Soldiers in buildings" in [rules.md](rules.md).
  - Decided on the way: a right click does everything (go in, storm, attack from afar), so there is no new button. X, the key for scattering, also brings them out. A ruin stays a ruin, and it still blocks the way and the view. Walls of forts never fall. Vehicles, riders and walking statues stay outside.

**16. Walls and gates.** Drag to build lines of wall, with corners by themselves and gates that open for friends. Tanks can break them, soldiers climb slowly, the Flood does not harm them. Path search knows them, and nobody can lock himself in or block a ramp for ever. The computer walls in what is worth it.
  - State: done. How it works: "Walls and gates" in [rules.md](rules.md).

**14. Upgrades.** Three for each union and one for each country, bought once in the technology building, seen on the units, each a choice and not a must. The computer buys them.
  - State: done, 16 upgrades in `data/game/upgrades.csv`. How it works and what was measured: "Upgrades" in [rules.md](rules.md#upgrades).

**23. Night.** A match by day, at dusk, at night, or with the time going on. At night sight is shorter, and searchlights, flares, windows and shots light the battle. It stays easy to read. Submarines, stealth and spies gain, air raids need light.
  - State: done. How it works: "Day and night" in [rules.md](rules.md#day-and-night). Not done: sounds of the night, and an order to switch off the lamps.
  - Decided on the way: the first choice is day. A base with power lights itself and sees as by day, so power is worth more at night. The hour is on a sign and nobody announces it.

**9. King of the harbour.** Hold the harbour in the middle for ten minutes in all. The clock stops when somebody contests it. It moves to another harbour once in a match, announced early. For 2 to 8 teams.
  - State: done. How it works: [harbour.md](harbour.md).

**15. Commander powers.** Smoke, repair drop, air photo, and "hold the tide": the sea stops for 30 seconds for everybody, and all clocks show it. They cost points that you earn in battle, not money. Two choices in a match, so no two matches are alike. **Built:** seven powers in two choices, for players and computers, with a switch in the set-up. Numbers, decisions and what is not even: [powers.md](powers.md).

**17. Mines.** Sea mines laid by ships that wait for keels, and land mines that the Flood washes away. Engineers and drones find and clear them. Own units go around their own. The computer lays them where enemies pass.

**18. Transports.** A landing ship and a transport helicopter for each union, for soldiers and vehicles. Load, unload, and drop on the move. The computer lands behind the lines at Flood.
  - State: done. How it works: "Transports" in [rules.md](rules.md). Not done: the ramps and doors of the models do not move, and nobody shoots from inside.

**21. Five more maps.** Gulf Coast, The Narrows, Gulf of Sidra, Pearl Estuary and Bayou from [maps.md](maps.md), each at a size of its own for 2 to 8 players, with everything that is in the game by then.
  - State: the owner wants big maps, so three maps for eight take their place. All three are done: Coral Isles, Amber Estuary and Ember Island, see "Big maps with fortresses" in [maps.md](maps.md).

**11. Daily challenge.** Every day one match for everybody: country, map, enemy and one or two special rules, worked out from the date without a network. Your best result for each day, a calendar, and a row of days.
  - State: done. How it works: [daily.md](daily.md).

**7. Story missions.** Two campaigns of five missions, one for each side, with a computer partner. Invented people, no real war, and no villains by nationality. Each mission teaches or uses one thing in a new way, has a surprise, and can be won in 15 to 30 minutes. Briefings with speech, words in the battle, saves between missions. *There: the tool, the page and the first two missions of the first campaign: [missions.md](missions.md). Still to come: three more, and the second campaign.*

**6. Controller.** A whole match and every menu can be played with it: a pointer that sticks to units, wheels for orders and building, groups, camera. Signs for the keys of the kinds in use. Changing to the mouse works at any moment.
  - State: done, but nobody has tried it with a real controller yet. How it works: [controller.md](controller.md).

**5. Languages.** All texts come from tables. English, German, French, Spanish and Arabic, with writing from right to left and a font that has the letters. Speech stays English with written lines. A test finds texts that are missing or do not fit. Nobody who speaks these languages has read them: say so in the menu.

**29. The big arsenal.** 63 new types: defences, warriors, vehicles and aircraft, for each union and for each country its own. The plan is in [arsenal.md](arsenal.md). Four parts, one pull request each. Rule 5 is lifted for it: armies change, so the expected fingerprint changes once for each part.

**30. Units that think better.** The owner's wish of December 26: "work on the units AI and make enhancements". It is about how each unit behaves between two orders, for the player as for the computer. First look, then build: play and watch fights of 10 to 200 units on the big maps with `tools/stage.sh`, `crowd` and `war`, write down what looks stupid with a picture and a number, and compare with "Unit AI and control" in [object-reference.md](object-reference.md), where much is designed that is not built. Then mend what a player sees most:
- **On the move:** no jams at ramps, bridges and gates, no units that turn on the spot, push each other or stay behind. A group arrives together, with tanks in front and guns, engineers and jammers behind. Idle ones give way.
- **In battle:** guns stay at their reach and step back from what comes close, weak units step behind strong ones, shots spread over several targets instead of all at one that is dying, each weapon goes for what it is good against, a group helps a neighbour who is shot at, and nobody stands still under fire that he cannot answer.
- **Danger:** out of fire, out of the red area of a strike, off the flats in time, not one by one into turrets.
- **Care:** hurt units drive to repair when the player allows it, with a switch that is easy to find. Engineers repair by themselves what is near. Abilities by themselves at the right moment.
- **Never against the player:** his order always wins, at once, and nobody runs after an enemy across half the map.
Measured with fights of the same armies, old against new, both ways round: the new behaviour has to win clearly, and the time of a tick may not grow.

State: done, as told in "What units do by themselves" in [rules.md](rules.md) and "Unit AI and control" in [object-reference.md](object-reference.md). Left out: engineers, jammers and healers do not choose their place in a fight by whom they help, and a group on a plain move does not wait for its slowest.

**31. Gold, oil and base vehicles.** The owner's wish of December 26: build only around bases, a vehicle from the factory that becomes a base anywhere, gold fields with trucks that grow again slowly, and oil refineries. The plan is in [economy.md](economy.md).

**32. Your place and your colour.** Before the match everybody chooses a start place on a picture of the map, for each computer too, or leaves it to chance. Places near each other are marked. Everybody has a colour of his own that nobody else can take, on units, buildings, lists and the small map. The signs stay, and a switch in the settings shows "me blue, allies green, enemies red". Storm Coast has grown and has eight start places too, so every map in the choice is for two to eight: [maps.md](maps.md).

**33. Allies who help each other.** The owner's wishes of December 27: "allies can ask each other's help, so that I can ask my allies to attack on something and they can ask me as well. But not making so much noise", and then: "no need to say something, maybe they act. Make it like RA3." So nobody talks: a mark on the map is the whole language, as with the partner of Red Alert 3.
- **You ask:** a key or a small button, and a click. On an enemy: *attack this*. On ground: *go there and hold it*. The same again takes it back. All computer allies are asked, or the one whose picture you click first.
- **They act.** No answer, no text, no voice. A thin mark in the colour of the ally stands at the target on both maps while his army is on its way, and it is gone when he has done it or cannot do it. No mark means that he does not come. He brings a real army, waits for yours when it is near, and protects his own base first.
- **They ask you** with the same mark: a ring in their colour on the small map and on the ground, and nothing else. No card, no question, no sound. Only when their base may fall, or when an attack together would win and alone it would not. One mark at a time, and it fades after half a minute.
- **Computers among themselves** help each other in the same way.
Measured with teams of computers: 2 against 2 and 4 against 4, with and without it. It must win more and not cost time.
  - State: done. How it works: [rules.md](rules.md#allies-who-help-each-other), the marks: [teams.md](teams.md#marks-of-allies). Teams on Hard with help won 38 and lost 30 of 76 matches (29 to 26 in 2 against 2, 9 to 4 in 4 against 4): not less, and not proven to be more. Help for a base went 140 times and came in time 83 times. A person who asked got help in most cases. Tried and taken out again, because teams with it won 95 and lost 117: allies who gather at one place for every attack, and a strike at the base of whoever attacks an ally.

**34 to 57. More than was asked for.** The owner's wish of the night to December 28: "I need you to impress me. Go wild." Each has its own description:
- **34. [Destruction](next/destruction.md).** Buildings, ships, vehicles and the ground break and burn by their kind. For the eye only.
- **35. [Film of the battle](next/film.md).** A short film of the match just played, made by the game itself from its replay.
- **36. [Giants](next/giants.md).** One walking fortress for each union, built in the open and shot apart piece by piece, with a switch in the set-up.
- **37. [War for the coast](next/conquest.md).** A campaign without end on a living map of an invented coast.
- **38. [Quick start and safe saves](next/speed.md).** Loading in half the time, a rare fault in a save, tests that do not depend on the clock.
- **39. [Soldiers](next/soldiers.md)** and **40. [ships and aircraft](next/fleet.md)** made with Blender, beside point 27.
- **41. [Faces of the commanders](next/faces.md).**
- **42. [A hunt for faults](next/hunt.md)** in everything together.
- **43. [Sea and sky](next/sea-sky.md)** and **44. [shots and hits](next/firepower.md).** For the eye only.
- **45. [Life in the world](next/living-world.md).** Villages, boats and bases that live, for the eye only.
- **46. [Characters](next/characters.md).** Each commander fights in a way of their own.
- **47. [Nature](next/nature.md).** Trees, bushes, plants and rocks made new, for the eye only.
- **48. [Smooth](next/smooth.md).** The sum of everything new, measured and made lighter.
- **49. [A new coast for every match](next/new-coast.md).** Land that the game draws by a number, as fair as the maps made by hand.
- **50. [Station Eleven](next/station-eleven.md).** The third campaign: Egypt, giants and the new maps.
- **51. [The screens as one piece](next/interface.md).** All pages looked at together, with judges.
- **52. [Together](next/together.md).** Matches with other people over a network, each computer with the whole match.
- **53. [The first and the last minute](next/first-last.md).** How a match begins and how it ends.
- **54. [Weight](next/weight.md).** Vehicles, ships, aircraft and buildings move as if they were heavy, for the eye only.
- **55. [The camera](next/camera.md).** A photo mode.
- **56. [Sharp battles](next/sharp-battles.md).** Twelve small battles of three to eight minutes with stars.
- **57. [Wild land](next/wild-land.md).** Once or twice in a match the land itself does something great.
- **58. [The armoury](next/armoury.md).** Every unit and building to look at from near and to try on a range.
- **59. [The music of the battle](next/music.md).** Music that knows what happens in the match.
- **60. [Your own coast](next/own-coast.md).** A player draws with a thick brush, and the game makes a real map of it.
