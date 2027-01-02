# The hunt for faults

Many things came into the game in two days, and each was tested for itself. The hunt tries them all together, so that the owner does not find the faults. What is wanted stands in [next/hunt.md](next/hunt.md).

## Three ways to look

| Who | How | What it finds |
| --- | --- | --- |
| **Machines that play** | `dotnet run -c Release --project src/SpeedTest -- hunt matches=100 minutes=60 threads=3` | Whole matches of computers with everything drawn by chance. `src/SpeedTest/Hunt.cs` |
| **Hands that click wildly** | `PARTS=hands tools/selftest.sh` | A player who presses, clicks, builds, loads and changes settings without a plan. `game/SelfTest.Hands.cs` |
| **Eyes** | `--diary=FOLDER` | A picture of a whole match every half minute, with all panels. `game/Diary.cs` |

### Machines that play

The number of a match is all that is needed to play it again.

| Word | What it does |
| --- | --- |
| `only=334` | This one match |
| `seconds=600` | No new match begins after ten minutes |
| `once` | Without the save in the middle and without the replay |
| `story` | What everybody has, every two minutes |
| `kind=bases` | Only this kind: `bases`, `survival`, `mission`, `vents`, `harbour`, `wild`, `giants`, `coast`. `coast` is a round of the war for the coast, with the gifts of all regions after some rounds, and only comes when it is asked for |
| `setup` | The set-up of each match, for a test |
| `trace=82,7600,600,20` | What the unit in slot 82 has in mind: from tick 7600, for 600 ticks, every 20. With `only=` |
| `ground` | With `trace`: the ground around it, and whether a way leads to safe ground |
| `less=Stuck` | Leaves a rule out |

**The rules that always hold:**

- Every unit has an owner, stands on the side of its owner and on the map, and has between 1 and its full health.
- Nobody belongs to a player who is out.
- Nobody stands in a building, a rock or a wall for two minutes.
- Nobody has an order and gets nowhere for four minutes. Who waits for the sea, for a wall to fall or on the sand at low water has a reason.
- No money below zero, no job paid with less than nothing, no two buildings on the same ground.
- No computer gives no order for six minutes.
- A match without a winner after an hour is told. It is only a fault when one side is much stronger.
- A match saved at any moment goes on in the same way, and a replay is the same match to the end.
- A line of wall before a gun of a computer has its gun, and does not stand between it and the base.
- `wild`: a player gives orders without sense beside those of his computer. They may do nothing, but they never break anything.

**Ferries.** `dotnet run -c Release --project src/SpeedTest -- ferries matches=60` calls squads and vehicles from anywhere on their land into a ship or a helicopter, sends it away and lets them out, with nobody in their way. It tells who never came in and who never came out. `from=5 matches=1 trace=3` follows one trip. `src/SpeedTest/Ferries.cs`

### Hands that click wildly

`-- --selftest --only=hands --hands=17 --seconds=600` is round 17, for ten minutes. In half of the matches a computer plays beside the hands, so that there is a big base. After an error it tells the last 14 things that were done. With `--fixed-fps 60` hardly a picture is drawn, and it goes ten times faster.

It looks at three things: no error is printed, Esc or a key leads out of every screen, and no text leaves its place.

## What was found and repaired

| Nr. | What the player would have seen | Why | Match |
| --- | --- | --- | --- |
| 1 | A tank stands half inside a new building and stays there | It called the last cell of the building near enough to the way out | 334 |
| 2 | On the big maps a soldier with nothing to do in deep water stands in the sea for the whole match | The way to safety asked how long a tank needs from there: for ever | 2004 |
| 3 | Small jets sit on their mother beyond the edge of the map | Nobody held her wings to the map | 1000 |
| 4 | A tank in a jam stands on a ledge of a cliff and never gets away | Friends pushed it corner to corner between two cliffs, where no way leads | 1000 |
| 5 | A new unit stands in front of its factory and does not go where it was sent | Its way was just being looked for when somebody finished a building, and it was told to step aside | 105 with `kind=giants` |
| 6 | Two units of the same player push each other for minutes and block the way | They pushed with exactly the same force. After 30 seconds friends do not hold a stuck unit up any more | 10505 |
| 7 | A warship drives against a rock for minutes instead of around it | It cut the corner of its way over ground that is dry at low water. A ship that gets nowhere now looks at the sea of this moment before it cuts | 452 with `kind=giants` |
| 8 | **After a bridge has fallen, new units stay inside their factory and follow no order, to the end of the match** | The map was measured anew with the buildings on it, so the inside of each factory was an island. It is measured without buildings now, as at the start | 454 with `kind=giants` |
| 9 | A truck stands in its own wall and stays there | As nr. 1, with a wall: the free cell beside it was near enough to call itself there | 452 with `kind=giants` |
| 10 | After a match of teams (2v2, 1v2) the result has the name and flag of one country above the numbers of the whole team | The table was made for two players | the pictures of a 1v2 |
| 11 | A computer that has lost its first base and has another one far away does nothing for the rest of the match, with 35,000 in its pocket. The match drags on until somebody finds its last building | Its next turret belonged to the old front, where nothing can be built any more, and everything finished behind it waited too | 13 with `kind=coast` |
| 12 | A computer's wall stands alone in the middle of its base | The gun behind it had fallen, or stood on the far side of the base. In 4 of 30 matches | 10 and 15 with `kind=coast` |
| 13 | Soldiers and vehicles called into a ship stay on the shore: 291 of 1,935 | They lost patience after a minute, while the ship was still on its way or they climbed down a bank; or they stood a hand's breadth too far from its door. Now 75 of 1,915, most of them because the ship waits for the sea | `ferries matches=42` |
| 14 | Engineers on whom a building came down stay inside it for minutes | A tank beside them pushed them back with exactly the force with which they walked out. As nr. 6, but on a step aside, where nobody counted how long they stood | 110 with `kind=coast` |
| 15 | On a busy computer the window closes without a word, although the match could not be saved | Closing waited four seconds for the save and then went on without its answer; the save needed five. It waits up to 20 now, with "Saving the match" on the screen, and a second wish to close still ends it at once | the part `saves` with eight busy processes beside it |
| 16 | The program ends, or the disk is full, while a setting or a won mission is written: all settings or all missions are gone | The old file was emptied first and then written. The new one is written beside it now and takes its place at one blow: `game/KeptFile.cs`. One that cannot be read is kept as `.old` | reading the code |
| 17 | A tank on the flats is called by a ship or a helicopter, runs from the sea and stays there. The transport comes for nothing | The way to safety took the place of the call. It goes on to the transport now as soon as it is safe | `ferries`: 5 of 42 matches |
| 18 | A vent with your own extractor on it says "You are taking it" for the rest of the match | An enemy was there for a moment before the extractor stood. With an extractor nobody takes the vent, so the count stood still, and the sign went on telling it | `--diary` on Storm Coast, four pictures of seven |
| 19 | After a match with friends the next one begins only for the host, and all others go on sitting at the table | Somebody who had watched got the third chair of a coast with two sides, and with it a team that this coast does not have. After a tournament, or when the host had changed | `WildEveningTests` |
| 20 | All look at the result, the host goes to the main menu, and each of the others sits at a table of his own. The evening is over | Nobody plays turns after the end, so after 23 seconds everybody counted as stuck and as led by a computer, and nobody of those can be the next host | the same |
| 21 | In the match after one that somebody has watched, all wait while his world is built anew, for no reason | The host still had his fingerprints of the match before and compared them with those of the new one | the same |
| 22 | Somebody comes back into a match with a new program, then the host goes: the score of the evening and the tournament are gone. Whoever comes late into a match of a tournament has one column too many in his score | He was told about the evening only at the table, and about the tournament never | the same |
| 23 | The host has played against a computer while a friend watched. He presses PLAY FROM HERE in the story, and the friend is thrown out | The new match took the place of the one with friends. The key is not there as long as friends sit with him | reading the code; the part `story` |
| 24 | A friend's program ends at the table and he is back within ten seconds. Later the host goes, and the evening falls into two | His program has another address then, and nobody told it to the others. They looked for him at the old one, as he was the next host | the same |
| 25 | Somebody plays on from a moment of the story, and all ships that had gone down before it are gone from the sea | A match that goes on from there was built without them. It gets those that his side had seen go down | reading the code; the part `story` |
| 26 | On a Turkish computer the English game writes SKİFF LANCER, on a German one 3.500 and 0,5x. On a Linux without the library ICU the game ends before its first picture | Capitals and numbers followed the computer, and Language.cs expects them in the English form. `Culture.cs` | the exported game under LANG=tr_TR.UTF-8; the part `languages` |
| 27 | The first start is broken off while .NET is unpacked (full disk, impatience), and the game never starts again | The engine writes first the note that says all is there, and then the libraries. `tools/note_last.py` puts the note last | the exported game with a folder that was left in the middle |
| 28 | In the photo mode the camera flies through the rock of the walking island, and a click on it finds the sea behind it | The photo mode knew houses, rocks and units, but not the island. It asks the same formula as the films now | the part `wrecks` |
| 29 | After a jump in a replay, or after changing sides in it, a ship that sinks in that picture lies there twice | It broke before the eyes of the player and was also in the list of those that had sunk before | the part `wrecks` |
| 30 | The first ship of its kind that anybody sees sinks at once and leaves no wreck, and a save does not know of it | Its model was not cut into pieces yet. It is written down now, and its wreck lies there as soon as the pieces are ready | the part `wrecks` |
| 31 | A tank of the walking island that a hypnotist has taken over vanishes when it stands still for a minute | Its crews are taken away when they get nowhere, whoever leads them | `IsleTests` |
| 32 | Three or more play, the match of one of them differs and he gets the right one. Seconds later it is said to differ again, and all wait once more | Numbers of his old world were still on their way and were taken for those of the new one | `TogetherTests` |
| 33 | The host crashes. The match stands for some 20 seconds more than it has to, and one friend loses his last orders. About one crash in three over a slow line | He had got more turns than the new host. He says how far he is only once, and more than the new host had was cut off: so he seemed to stand still | `TogetherTests` |
| 34 | On the map of the story the walking island is missing, in the only match that is about it | It is no army and no building. `Chart.Isle.cs`, `StoryMap.Isle.cs` | the part `isle2` |
| 35 | Somebody loses his last base to the island while friends go on: what he had paid for is gone, nobody hears of it, and he sees a key for a new command that nothing of his can build | Survival has all this, the island had not | `IsleTests` |
| 36 | After a mission for two at the table, the host has the country of the story in the next match and not his own | The table forgot whose the chair was. It keeps country, colour and place of a person now | the part `kinds` |
| 37 | On the map of the war units and buildings are up to a fifth darker in places that move | The shadows of the clouds of the last battle still lay there. A battle takes its clouds away when it ends | the part `mixed` |
| 38 | A friend who comes late, comes back or looks through other eyes finds no wreck on the floor of the sea. At the end his table ranks the beaten sides in another order than the table of his friends, and his curve begins in the middle | The state of a match tells the rules, and not what the screens remember. It goes along with it now: `Past.cs` | `TogetherTests`, the part `evening` |
| 39 | The walking island kneels down on a line of walls, and the line stands on inside its rock and stops everybody who goes up on it | Only units and buildings below it were lost, and walls are neither. What is built on its deck falls too when it gets up | `IsleTests` |
| 40 | At the walking island, and on own coasts of single islands, a gold smelter is for sale (the tip on own coasts even tells you to build it), and there is no gold anywhere | Gold is laid only where trucks get from every start place to every other one. Where no field was laid nobody can buy a smelter or a truck now | `GoldTests` |
| 41 | The match waits for a friend for longer than six seconds. A line that you draw meanwhile fades away, and comes back when he does | The screen gave up a line that the match had not got after six seconds. It keeps it now as long as its order is on its way | the part `planstogether` |
| 42 | Somebody crashes in the last match of a tournament, comes back with a new program and becomes the host: the evening has a cup, and nobody has won it | He had never seen the table and knew no names. The host tells them to him now | `EveningTests` |
| 43 | At the goodbye after a tournament the replay of the greatest moment is missing | It is found by its coast and its length, and the tournament was kept with the length of all its matches together. It has that of its last one now | `EveningTests` |
| 44 | At the end of a long war that many friends have fought, the key for a new war is below the screen | All who ever fought stand in the list. From six friends on it scrolls | the part `ends` |
| 45 | King of the harbour on a coast that somebody has drawn: the loading screen comes, and then the first screen again without a word. On 16 of the 20 samples, with some seas and numbers of players | No place there was good enough for a harbour. The best of the others is taken now, only where the match failed before | `HarbourTests` |
| 46 | A race for vents on a drawn coast without flats ends with an error. On 8 of the 20 samples | There were no vents at all. Those on the land count then, or up to three are laid where everybody gets to | `OwnCoastTests` |
| 47 | Friends race for vents without a computer. One of them loses his connection, and he can never come back | The computer that led for him had made its map of ways then, and it went along with the state: 75 MB on Storm Coast. It is made when the match begins now, and the state has 6 MB | `TogetherTests` |
| 48 | In the first match, in German and Arabic with large letters, the card of a commander who speaks lies on the strip with the first keys | He stands above it now as long as it is there | the part `commanders` |
| 49 | With a controller nobody can draw a cross before the match: two arrows come of it | The second stroke had to come within 0.75 s, the time for a mouse. It has 1.6 s now, as in the match | the part `starts` |
| 50 | At the table of a friend you take another side and press READY at once, and you sit on the old side again | READY took the whole chair along, as it was in the table that had not come back yet. What was just wished counts now: `Session.Mine` | `TogetherTests` |

**Wild evenings.** `tests/Rules.Tests/WildEveningTests.cs` plays evenings in which friends come late, crash, go, come back, ask for armies, play tournaments and change the coast at any moment, over a bad network. The match is only a number that every turn changes, so an evening takes a second and two who do not agree are found at once. At the end all have to sit at one table with one score. It found repairs 19 to 22 and 24. More of them: `WILD=1000 dotnet test --filter Wild_evenings` in that folder.

**The fresh reader.** At the end somebody read the repairs who had not made them, and found faults in repairs 11, 13 and 17: a tank that had run from the sea kept its ship from letting the others out, went to the ship against a newer order, and a planned ship could wait for ever for somebody on his way. Each has a test in `TransportTests.cs` now that failed before. A computer that finds no place for a building builds something else for four minutes, instead of ordering the same again at once.

All repairs but the sixth have a test that failed before. For repair 6 no small test did: the jam needs the exact places of a grown base. It was tried in the match itself, with the new rule from the tick of the jam on: without it the two stood there to the end, with it both drove on after 30 seconds. A march of 50 units (`march 50 8` on Storm Coast and Great Delta) takes exactly as long as before.

**Somebody in a hurry.** `-- --selftest --only=hurry --seconds=900 --from=7` begins matches of all kinds, leaves them at any picture, begins the next one at once, saves, loads and presses Esc while something loads. Every ten matches it says how much memory is left in use. 450 matches without a fault and without growth, and 57 under a clean-up that runs all the time (December 29, 2026).

**Wild islands.** `tests/Rules.Tests/WildIsleTests.cs` plays matches against the walking island for one to four, in which parts go in any order, bases fall, units, trucks and ships lie where it kneels, everything is given, saved and loaded, and the last base and the heart go in the same tick. 166 of them held (December 29, 2026); `WILD_ISLES=200` for more. The part `isle2` does the same in the game: saved in everything that it does, the menu and the photo mode while it falls, and a whole match as replay with jumps, story and photo. Over a bad network (120 to 200 ms, a loss of 10 to 30 %) 13 matches for two to four were played with crashes, comings and goings of everybody, also of the host, in each act, at 1, 4 and 16 times the speed.

**An evening of all kinds.** `--only=kinds` chooses every kind of match after every other, on the start page and at the table, and compares the set-up and the keys. `--only=mixed` plays matches of different kinds in one start of the game and compares each with the first of its kind: set-up, print of the rules, keys, who takes the mouse, volumes, what is in the scene, and all static numbers and texts. It takes six of twelve kinds by chance; `--all` plays each after each other, `--kinds=` names them. Static fields that hold an object are not compared, and each match stops after its first seconds. Memory stays flat over 31 matches: the program itself grows by 14 to 30 MB a match on Linux, but that is room that it keeps free (in use: 995 MB, then 1,005 MB 30 matches later).

**The exported game** (0.21 for Linux, December 29, 2026). `TidebreakWars.x86_64 -- --selftest --only=PART` works there too, with xvfb and a software renderer.

- All parts of the self-test pass but `commanders`: it copies a raw sound file out of the project, and a package has none. The voices themselves are there and are played.
- `signs` failed once beside three other games: the machine stood still for 26 seconds, and most likely a computer then led the army of whoever was away. Alone it passed twice in the package and twice from the project.
- All 7,152 places to which the package leads are in it. Pictures, sounds, tables and maps are the same bytes as in the project. Mac, Windows and Linux have the same files of the game and the same rules, so they can play together. Only .NET itself differs, and a Mac has it beside the package instead of in it.
- Two copies played together over 127.0.0.1. The game began again by itself for a very large screen and for the speed test. There each start of the test was tried alone: with 6 to 14 seconds for a picture more than the 120 seconds went by in which the next part has to begin.
- **Open:** two starts within a moment, the first ones of a new version, unpack .NET into the same folder at the same time, and one of the two dies. It was met once by chance here and 2 times in 3 on purpose. The next start is well. Only the engine could do better, or a package with .NET beside the program.
- Not tried: a real Mac or Windows, a graphics card, a sound that somebody hears, a controller in the hand.

## Lost in the middle of a call

"Handle is not initialized", `FATAL: Condition "gchandle.is_released()"`, or the program just ends: C# gives the engine only the address of a picture or a mesh. When no line after the call uses it, the clean-up of C# may take it while the engine is still at work. It needs a clean-up in exactly that moment, so it is rare, and it can happen to a player.

`-- --selftest --only=cleanup --seconds=120` lets the clean-up run all the time while pages and matches come and go. The build with `-p:Optimize=true` is the hard one, and it is what players get.

**The remedy is a step of the build.** After the compiler, `src/Holder` goes through the finished `TidebreakWars.dll` and puts a hold behind every call of the engine, about 17,500 of them. It holds pictures, materials, lists, `Variant` and `Callable` until the call has ended. Nodes are left out: the library of the engine holds their wrappers for as long as they live. Nobody has to think of it while writing.

| The part `cleanup`, optimised build | Before | Now |
| --- | --- | --- |
| The maps of the set-up only, 80 s | the program ended in 3 of 3 runs, and in 3 of 3 of the debug build | – |
| Pages and matches, 300 s with a window | ended in 3 of 3, with the pictures and meshes held by hand already | 0 of 3, and no error |

**Lists that are left out.** When a call can take a list and gets none, the library of the engine makes an empty one inside the call and does not hold it. The step puts in an empty list that is held, at all such places (14 when this was written). `ResourceLoader.LoadThreadedGetStatus` was one: the armoury asks it many times in each picture, and version 0.18 can die there. `cleanup` asks it again and again: before, 3 of 3 runs died within seconds, with it 0 of 3 after at least 125,000 questions each. The library was searched for everything else that it makes inside a call and hands to the engine: nothing more that the game uses. `--sweep` lets the clean-up run all the time in any part of the self-test. After each clean-up the game has as long as it took: without that the two sweepers left it three hundredths of a processor, and the part `cleanup` seemed to hang. With `--hard` they never rest. It needs about two minutes, so give it a clock of 240 s.

**A picture that is loaded again and again.** `SwapGCHandleForType: Handle is not initialized` came twice in one run of `kinds`, from the small pictures in the window of the rules. Each time it opened they were loaded, and nobody in C# held them. The engine still had the picture and handed it out again, most likely in the moment in which the clean-up was letting go of the C# side. `Handed.Picture` keeps them now: small ones for good, and the last 6 large ones. The pages ask only there. It could not be made to happen on purpose: 2,443 openings of the rules with `--sweep` and one whole run of `kinds --sweep` showed nothing before the change either. So the cause is read from the stack and not proven. `--only=cleanup --again=rules,help --seconds=80` opens the same pages again and again.

**A picture that is let go beside the drawing.** `FreeGCHandle: Handle is not initialized` came once, in `languages2` on the last page of a war together. The picture of the victory was unpacked beside the drawing, handed over there and let go there at once. A picture from another thread goes into a queue of the engine first (surely in the test's drawing with OpenGL), and the main thread lets go of it later: both at the same moment. `Handed.Leave` lets go of it on the main thread. It was the only place of this kind. The cause is read from the stack and the code; it did not happen again on purpose.

**The library of the engine is shipped with three repairs.** The first: GodotSharp 4.8 passes the address of a field inside a C# object when it gives back a list, a table, a name or a path, and does not hold the object in its place. The clean-up may move it at that moment. The engine then gives back what belongs to somebody else, and the program dies there or later: once in the sound thread, on a name that was damaged. It can happen everywhere, very rarely. `src/Holder/Library.cs` changes these five methods in the `GodotSharp.dll` of an export, so that the value lies in a local variable first. `tools/publish_check.sh` looks for it. 

The five methods are `Dispose` of `godot_array`, `godot_dictionary`, `godot_node_path`, `godot_string_name` and `godot_variant` in `Godot.NativeInterop`. For a list, and in the same way for the others:

| Before | After |
| --- | --- |
| `if (_p != null) { godotsharp_array_destroy(ref this); _p = null; }` | `if (_p != null) { var still = this; godotsharp_array_destroy(ref still); _p = null; }` |

**The second repair of the library: whoever owns it is held.** A list, a table, a name, a path or a `Variant` in C# is an object with the value of the engine inside. The library takes the inside out, hands it to the engine and never looks at the object again. So the clean-up may take the object during the call, and what was inside goes with it. The library does this in itself too, where the game has no hand in it: when it tells the engine about a class, for example, which it does while a replay opens. `HoldOwners` in `Library.cs` puts the owner into a variable of its own at each such place, about 20,000 of them, and holds it until after the calls that get such an inside.

| `Array.Add`, shortened | |
| --- | --- |
| Before | `NativeFuncs.godotsharp_array_add(ref self, (godot_variant)item.NativeVar);` |
| After | the same, and then `GC.KeepAlive(this); GC.KeepAlive(item._disposer);` |

The field `_disposer` of `Variant` was private and is open inside the library now. Nothing else changes. In 50 seconds the test with `--lists` made as many lists as without this repair (1.12 and 1.35 million with it, 1.15 million without), so it costs no speed that can be seen there.

It works for one library only, 4.8.0+6b1d9928. With any other the publish stops with `error HOLD1`. After an update of Godot: look at these methods, try `--lists` with the new engine as it comes, and then change the version in `Library.cs`, or take the target `RepairTheLibrary` out when the fault is gone.

| Lists, tables and names made and dropped for 50 s under a clean-up without a pause | Died |
| --- | --- |
| Library as it comes | 4 of 6 |
| With the repair, and two to three times as many of them | 0 of 9 |

**The third repair of the library: names that lie still.** When the engine learns about a class, `GetPropertyInfoListForType` writes down for each field *where* the name of its class lies, inside a C# object, and the engine reads it a moment later. When the clean-up moves the object in between, the engine reads what lies there now and counts it up as if it were a name: the program dies at once, or later and somewhere else. It is the only such place in the library. `StillNames` in `Library.cs` copies each name to memory outside of C# first. It was found in the core of a program that had died in `cleanup` ([steady.md](steady.md)).

| `cleanup`, the library tells of 150 classes while everything moves | Names read from a wrong place |
| --- | --- |
| With two repairs | 93 and 123 of 265 |
| With three | 0 of 265, twice |

**How often a player would have met it.** Too rarely to be counted in an hour. On the engine as it comes, with the clean-up as it comes, nothing died in 50 minutes of the armoury (30 runs) and in two times 50 minutes of drawn battles at 16 times the speed (137 minutes of matches and more in each, about 1,740 clean-ups). So it is probably less than once in an hour of either, and more cannot be said. `--only=cleanup --whole=30` plays such matches.

| Under a clean-up that runs all the time | Died before | With both repairs |
| --- | --- | --- |
| The armoury | 3 of 7 | 0 of 12 |
| A replay opened again and again (`--only=replays --sweep --hard --more=100`) | 2 of about 6 runs, after 20 to 40 times | 0 of 6 runs, 600 times |
| The parts evening, duo, alliance, own, photo, replays, together, friends, race, rivals, story, saves | not tried | 0 of 12, once each |
| A drawn match of two computers | not tried | alive after 50 minutes; it is so slow then that the match had not ended |

One run with both repairs died all the same, the first time that it opened a replay, and left no trace. It did not come again. In `saves` one limit of time is not kept under such a clean-up; without it all is well.

**A game that is started from the checkout gets it from a copy.** Godot takes its own library then, from the folder where it is installed, and not the one of the game. So `tools/play.sh` and `tools/parts.py` ask `tools/engine.sh` which Godot to start. It makes a repaired copy once, in `~/.cache/tidebreak` (about 220 MB), and anew when Godot or the repair changes. The installed Godot is only read.

- **Before it is used** the new copy has to say its version and to open the menu of the game without a window. At every later start it has to say its version.
- **The way back:** when the copy cannot be made, signed or started, or does not answer in time, one line says so and Godot is started as it is. A copy that did not start is not tried again until its folder is deleted. `AS_IT_COMES=1 tools/play.sh` never takes the copy.
- **On a Mac it asks first**, once, before anything is copied: why, what is done and where, and "Make it? [y/n]". The answer is kept in `~/.cache/tidebreak/answer`. With "n", without an answer or without a terminal Godot is started as it is; only "n" is remembered. To change one's mind: `ASK=1 tools/play.sh`. `tools/parts.py` asks in the same way.
- **Why it asks:** the copy loses the mark "came from the internet" and gets a signature of this computer, because a changed app has no valid one any more. Its rights to run are those of any program that was built there.
- **Tried on Linux** (December 31, 2026): a fresh copy, the second start (0.1 s more), a changed repair, a link and a space in the path, no .NET, a folder that cannot be written, a copy that is broken, hangs or breaks later, a game that does not open, three starts at once, and an app laid out as on a Mac with stand-ins for `codesign` and `xattr`. The originals and the files of the player stayed as they were.
- **Only a Mac can show:** whether it starts the app with its new signature, whether it asks something at the first start (the firewall for matches with friends, or the right to change apps for the terminal), and whether the first start is slower because the graphics card gets its programs anew.

**To try it on the Mac:** `tools/play.sh`. The first start after the change is fetched still runs the old script, the second one asks. After "y" it says "A repaired copy of Godot is made" and then "It is made". When it says "Godot is used as it is", the line tells why.

By hand, for a copy somewhere else:

    tools/repaired_engine.sh FOLDER_OF_GODOT COPY          # on a Mac: tools/repaired_engine.sh ~/Godot48/Godot_mono.app ~/Godot48/Godot_repaired.app
    $GODOT --headless --path game -- --selftest --only=cleanup --seconds=50 --lists    # dies soon without the repair

No exported game was started.

**"Disposable not registered", signal 6 or 11** (part `cleanup`, twice on December 31, 2026) is this same fault and none of the game. Both times the test ran on Godot as it comes. A list is given back while the clean-up moves it. The engine then reads and changes what lies at the old address by now. What was hit differs each time, most likely: when it is the register of the lists, the next list is not found in it and the program ends with these words; otherwise it dies without any. `tools/library_test.sh` shows both in an empty project:

| 30 runs of 20 s each, in turns | Died |
| --- | --- |
| Godot 4.8 as it comes | 12: 3 by signal 6, 9 by signal 11 |
| With the repair that players get | 0 |

- **Players have the repair** in every export, and `tools/publish_check.sh` refuses one without it.
- **The tests and a game started from the checkout had not.** Both take the repaired copy now, see above. `tools/selftest.sh` alone, `tools/mac_speed.sh` and the tools for pictures still take Godot as it is.
- **After an update of Godot:** `tools/library_test.sh 30`. When none dies, the repair can go.

**"The caller thread can't call propagate_notification() on /root"** in a report means that the program was dying already: the engine tells the whole tree of it from the thread that failed. Look for the cause elsewhere.

Surfaces go in through `Handed.Surface`, which holds its lists by hand. The build for players goes through the same step: `tools/publish_check.sh` builds the code for a Mac, Windows and Linux as the export does and looks for the mark of the step in it. No exported game was started.

**What is left to the clean-up.** The hold does not help when the game lets go of a shape itself and loads the same file again: the engine stumbles while the clean-up of C# takes the old one. `UnitModels.LoadLevels` did that with the two coarse shapes of each soldier. It was found by the part `languages`, once in a full test. `cleanup` loads and drops the units again and again now: the error came in the first run, after 23 seconds at most. The shapes are given back at once now.

**The end of the program.** The program sometimes died while it closed, five times in about 200 runs on December 28, 2026, after `SELFTEST PASS`, so nobody noticed. The player reads then that the game quit unexpectedly. Work beside the drawing still went on while the engine was taken down. So all such work of the game goes through `game/Beside.cs` now, and `Timeline.Busy` counts that of the replays (the packing of a state in a match together, `Referee.cs`, is not counted), and so does the end: `Beside.Quit` stops the match and waits up to 15 seconds until nothing is under way. If something still goes on then, the warning names who began it. After 0.3 seconds the sound is off, the picture black and the window down, so that nobody looks at a frozen game. `tools/check.py` finds a `Task.Run`, a `new Thread` or a `GetTree().Quit` anywhere else, and `tools/selftest.sh` fails when the program dies at any time.

`tools/goodbye.sh 300 4` closes the game 300 times from the menu, from a match and while one is loading; with `--hasty` it ends as before.

| 300 endings each, without a screen, debug build | Without the step of the build | With it |
| --- | --- | --- |
| At once, as before | 7 died, all while loading | 4 died, all while loading |
| `Beside.Quit` waits | 0 | 0 |

The part `eleven` died twice in three full tests of December 28, 2026, before `Beside.Quit`, with "Leaked unsafe reference" above it. It could not be made to die again: 96 endings beside other work, 60 of them with `--hasty`, and 0 deaths. So nobody knows whether `Beside.Quit` is the remedy for that one. As a precaution it collects once at the end and lets the clean-up of C# rest, and the self-test takes out its logger.

**How long the wait is** (a2399ce3, four processors with two other busy processes): 200 quick endings, usual 11 ms, nine of ten under 3.1 s, worst 5.2 s, 0 deaths; 24 runs of the part `cleanup`, usual 1.7 s, worst 2.8 s, 0 deaths. The first patience of four seconds was too short for the worst one.

Not tried: a Mac, the end after a long match.

**Once more, in 0.34 before it went out.** The pictures of the build menu take the colour of the player, painted by a thread beside the game. It asked the engine for the same pictures that the menus show (`GD.Load`, then `GetImage`) and let go of its own ones itself. Of 112 parts of the full test one ended with signal 11, when a match began right after another. `starts` now begins and ends sixty such rounds, with the clean-up of C# in between, and `--selftest --only=starts --coats=400` goes on for a minute: with the old code 3 of 4 runs ended with "Handle is not initialized" or without a word, now 0 of 12. An exported game passes it too. The repair: the thread reads the file of the picture itself (`CoatPictures.Blue`) and shares nothing. `CacheMode.Ignore` was tried and did not help, the engine hands out the shared one all the same.

## Every limit in seconds, and what a slow computer loses

Looked for in all of `game/`, `src/Saves`, `src/Record`, `src/Conquest` and `src/Together` on December 28, 2026. By reading, except where numbers stand.

| Limit | What it decides | On a slow computer |
| --- | --- | --- |
| 20 s, `Main.Saving.cs` | How long closing waits for the save | Was 4 s and closed without a word when the save had failed: repair 15. After 20 s it asks, "Still saving": Wait or Close. Who does nothing waits. Whoever wishes again to close is asked at once, and the third time it closes |
| 15 s, `Beside.cs` | How long the program waits for work beside the drawing | Was 4 s, and 5.2 s were measured. Saves and replays that are being written count now, too; before, only the 20 s above waited for them |
| 1.5 s and 10 s, `Referee.cs` | When a match together waits for somebody, and when a computer plays for him | He loses command for a while and gets it back when his computer has caught up |
| 60 s and 180 s, `Referee.cs` | How long the others wait while somebody loads | A computer plays for him. He comes in later |
| 10 s and 13 s, `Referee.cs` | When somebody has left the table, and when the host is gone | The match goes on with another host |
| 8 s, `Session.cs`, and 5 s, `Referee.cs` | How long somebody who joins waits for an answer, and the host for the first word of a stranger | He reads that nobody answers and can try again |
| 8 s and 20 s, `Referee.cs` | How long a new host waits for the others, and when somebody goes on alone | The match goes on, with computers for those who are missing |
| 0.5 s, `Main.cs` | Whether the flight at the start is shown in a match together | No flight |
| 14 ms, `Battle.cs` | How much of the rules is worked out in one picture | The match goes slower, and nothing is left out |
| 2 s, `Keys.cs` | How long the names of keys are remembered | Nothing |
| 0.15 and 0.25 s, `CoastWork.cs`, `Ahead.cs` | When a map is prepared ahead | It loads later |

No limit: saving before a match is left, records, the war for the coast, missions, settings, photos. They are written before the game goes on, or waited for. When one of the small files cannot be written at all, only the log says so.

## What is not a fault

- **Tanks wait for minutes** at the water with a slow sea: they wait for low water.
- **A Lightkeeper or a Markhor stands for minutes** in the middle of an attack: who protects others stops where enemy fire begins, and goes on when it is safe.
- **Ships lie on the sand** for a whole low water. The computers' fleets are pushed there by their own ships in narrow harbours.
- **Two Easy computers** against each other can take longer than an hour: an Easy army stays small, however much money it has.

- **A computer's short wall with a gate in the middle of its base** is meant: it stands before a gun, on the side from which enemies come.
- **The tip "The sea comes back" at high water** in the pictures of `--diary`: the tip stays for some real seconds, and the diary jumps ahead in the match.

## What was decided about matters of taste

- **The last buildings of a beaten side show.** A side that has had nothing that makes units for two minutes, and had something before, shows all its buildings to its enemies until it makes units again. The command structure does not count, it only makes buildings. Two minutes, because a power plant and barracks take half a minute: whoever could still build them has done so. The small map marks each building once. No news and no voice, and nobody gives up by himself. It is a rule (`Match.LastStand.cs`), so it is the same in a match together and in a replay. Missions and survival do not have it: they end in their own way.
- **A small file that cannot be written** (settings, won missions, name) is told once in a run of the program.
- **Who waits for a transport** has a small ship over him while he is selected.

## Open

**For the thread that measures the levels** after the characters have joined, the three missions Cold Post, The Mount and Nine Arms: see the two points about Admiral below.


- **Ferries:** 81 of 1,915 who are called do not come in within four minutes, with nobody in the way: most wait for the sea with their ship, and a few stand a little too far away.

- **Cold Post is easier on Admiral** since the hunt: 8 of 11 pilots with skills from 81 to 100 win, and 4 of 11 before. The ice patrol is the one of Hard, and there is one hornet squad less in each of the last waves. Its test asks three pilots there, and two have to win. On Hard 6 of 11 win.
- **The Mount and Nine Arms on Admiral** are won by the best pilot and lost by those with skill 90 and 80.
- **Matches with unlimited money** often have no winner after an hour: computers of the same level keep each other in balance.
- **Six computers with unlimited money** make 2,600 to 3,300 units and things in half an hour. The half minute with the most work then took 44 to 60 ms a tick beside other work on four processors; a tick has 50. It was not measured alone yet.
