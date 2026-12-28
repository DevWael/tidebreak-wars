You make **the soldiers** of the game Tidebreak Wars (Godot 4.8 .NET, C#) as good as its new buildings and tanks. Your branch: `soldiers`.

**Why.** All buildings and vehicles are being made anew with Blender (docs/models.md) and look rich. The soldiers are still simple blocks that slide more than they walk. In the new film of the battle, where the camera comes near, they are what spoils the picture.

**To do:**
- **All soldiers, warriors and heroes of both unions and of the ten countries** (tools/models/soldiers.py, warriors.py, warriors_countries.py, hideouts and whoever else walks): new bodies with a clear outline from the normal height (205 m) and a good look from 15 m. What a man does must be seen at once: rifle, rockets, engineer, medic, diver, heavy armour. Slightly larger heads, hands and weapons than in life, as in good strategy games. NATO calm, white and blue-grey, technical; the Soviet side coats, leather, brass and warm steel. The colour of the side in large fields on shoulders, helmet or back. Respect (docs/countries.md) for each country: no caricature.
- **They move like people:** walk, run, kneel to shoot, aim, throw, work with a tool, swim, climb out of a vehicle, look around when they stand, fall in several ways, are thrown by a blast. In a squad nobody moves exactly like his neighbour. Many hundred of them must cost little: look how soldiers are drawn now (game/Crowds.cs, UnitModels.cs) and choose the cheapest good way, for example the movement baked into a texture and read by the shader, one drawing for a whole kind.
- **Portraits** of all of them anew (tools/portraits.sh).
- Nothing changes in the rules: size, speed, place of the shots and fingerprints stay.

The Blender thread keeps kit.py, details.py and paints.py; put your shapes into files of your own and tell me when a common word has to change. Show: a parade of all, before and after, from near and from the normal height, and strips of the movements.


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

**Others at work at the same time:** conquest, destruction, battle film, giants, speed of loading, new maps, Blender buildings, soldiers, ships and aircraft, faces of the commanders, a hunt for faults, balance, fair starts, languages. Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
