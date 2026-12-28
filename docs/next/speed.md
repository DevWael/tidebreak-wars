You make the game Tidebreak Wars (Godot 4.8 .NET, C#) **quick to start and its saves unbreakable**. Your branch: `quick`.

**1. Loading.** A match on Salt Coast takes 6 to 7.3 s from START to the first picture, Great Delta 8.6 s, and the largest map loads a save in 10 to 11 s on a slow machine. It has grown by 1.4 s in one day (docs/speed.md). Goal: half of it, with the same picture and the same fingerprint. Find out where the time goes with a real profile, not by guessing: work that could be done side by side on several processors, done once and kept, made ahead by a tool, done while the player still chooses the map in the menu, or after the first picture. Mind the memory (2 GB with a large map; the owner plays on a Mac, others may have 8 GB). A second match, and the same map again, should start much faster. Also look at the start of the program itself up to the home screen, and at the way back from a match.

**2. A watch over it:** a check in the self-test that fails when loading gets clearly slower again, by counting work and not by the clock if possible.

**3. A fault that was seen once.** The rules test `StateForVentsOnLargeMapsTests` ("Great Delta", Vents, Slow, 8 players) failed one time in the full test on a branch whose rules are those of main: "A difference for the save of tick 625: World._patient[5]._field". The two fingerprints were the same. Alone it passes: at least six times on two machines. `_patient` is the finder of ways that takes its time (src/Rules/World.Orders.cs), `_field` its distances to the goal (src/Rules/PathFinder.Far.cs, Measure), and src/Saves/LeftOut.cs (SearchPart) saves them only while such a search is under way. Find the cause: something that two matches in one process share, something not saved, or only a comparison of leftovers that mean nothing? Prove it by a test that fails before and passes after. If it can not be made to happen after a thorough try, say what you have ruled out.

**4. Tests that measure by the clock** in game/SelfTest.Saves.cs (a save under 50 ms, a large map loaded in 10 s, waits counted in frames for work that another thread does, such as the button "Go on without it") fail when the computer is busy. Make them reliable and still strict. The same for "at a higher speed of the game everything is faster".

**5. The full test** (tools/test_all.sh) takes half an hour to an hour in each of some ten threads. Make it clearly faster without leaving out a check: what do the parts wait for, which work is done again and again, what could run side by side without filling the memory (15 GB; a language part takes up to 5.4 GB: why)?

Small steps, each measured before and after on the same machine and in turns, each in docs/speed.md.



**Start** from main (at the time you read this, or newer). Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays alone against computers. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**Must hold:**
- The computers use it well at every level (Builder.Worth, no line for a single type), are not helpless against it, and never lock themselves in.
- Works with saves (a new field of `Battle` needs a place in `BattleMemory` or `Battle.NotKept`), fog, 2 to 8 players, allies, every sea speed.
- Matches that do not use it stay the same, with the same fingerprint, if that is possible; if not, once and with the reason in the pull request.
- The time of a tick with eight computers is at its limit: measure it.
- Balance measured as in docs/threads.md rule 6.

**The owner's words tonight: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**Texts.** Few words on the screen. No helper lines (docs/wording.md, rule 8): the owner dislikes every line that explains the screen. Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json (docs/languages.md; `python3 tools/languages.py` and `tools/check.py` say what is missing). The other eleven languages come from the languages thread after the join; missing texts there are no fault of yours. Arabic is read from right to left: look at it too.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock. The check "a long ship breaks into three that sail on" fails on main; the repair comes soon.

**Main moves tonight:** in about an hour it gets missions 3 and 4, the controller and new Blender models. Begin with what is yours alone and merge main when I tell you. Every new screen or button must then also work with the controller (docs/controller.md comes with it).

**Others at work at the same time:** conquest, destruction, battle film, giants, speed of loading, story missions, new maps, Blender buildings, balance, fair starts, languages. Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
