You bring **life into the world** of the game Tidebreak Wars (Godot 4.8 .NET, C#). Your branch: `living-world`.

**Why.** Maps, models, sea and battles look good now, but between the armies nothing moves. A war is told by what it passes: the owner should zoom in on a village before the first shot and find people there.

**To do** (look first at game/Scenery*.cs, Terrain*.cs, docs/maps.md, docs/destruction.md, tools/blender):
- **Before the war comes:** fishing boats go out with the tide and lie on the sand at low water, people on the quays and in the fields, washing on lines, smoke from chimneys, lamps in the windows at night, sheep, dogs, herons in the shallows, cars and carts on the roads, a small train or a cable car where a map has the ground for it. What moves follows the tide: that is this game's own idea.
- **When it comes:** sirens or bells, people run home or away along the roads, boats flee, birds rise, lights go out near a battle, doors close. Nobody of them is ever hurt or shown hurt: they are gone before a shell falls. When a place has been quiet for some minutes, they come back carefully.
- **In the bases:** workers, forklifts, cranes that swing, welders at a building that grows, crews who run to their aircraft, flags, steam, a cook. Each building shows what it does. Few and well placed is better than many.
- **Each map its own life:** Great Delta is not Northern Fjords. Follow Respect in docs/countries.md: real warmth, no clichés.
- **Settings:** part of the picture settings that exist.

For the eye only: no rule, no fingerprint, no save changes, no unit that one could take for one's own: small, in calm colours, no colours of the sides. It must work with films, replays with jumps, fog, night, storm, and all maps.

**Speed.** Hundreds of small things need one draw for each kind (instances moved in a shader or in few updates), and nothing at a distance. Count draws and triangles before and after, stay inside the budget (`--budget`), write the numbers into docs/speed.md.

**Start** from origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you, without asking; your pull request goes to main. Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays alone against computers. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**Must hold:**
- The computers use it well at every level (Builder.Worth, no line for a single type), are not helpless against it, and never lock themselves in.
- Works with saves (a new field of `Battle` needs a place in `BattleMemory` or `Battle.NotKept`), fog, 2 to 8 players, allies, every sea speed.
- Matches that do not use it stay the same, with the same fingerprint, if that is possible; if not, once and with the reason in the pull request.
- The time of a tick with eight computers is at its limit: measure it.
- Balance measured as in docs/threads.md rule 6.

**The owner's words tonight: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**Texts.** Few words on the screen. No helper lines (docs/wording.md, rule 8): the owner dislikes every line that explains the screen. Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json (docs/languages.md; `python3 tools/languages.py` and `tools/check.py` say what is missing). The other eleven languages come from the languages thread after the join; missing texts there are no fault of yours. Arabic is read from right to left: look at it too.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock.

**Others at work at the same time:** conquest, new maps, Blender buildings, soldiers, sea and sky, shots and hits, a hunt for faults, balance, fair starts, languages, and characters of the commanders (branch characters). Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
