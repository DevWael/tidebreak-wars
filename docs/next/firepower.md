You make **the shots and hits** of the game Tidebreak Wars (Godot 4.8 .NET, C#) strong: what every weapon looks like from the muzzle to the hit. Your branch: `firepower`.

**Why.** The owner said it twice: hits must feel strong ("the airship hits should be bigger", "it should be stronger"). New models, giants and destruction are in; what flies between the armies is still partly the same tracer, flash and puff for many weapons.

**To do** (look first at game/Effects*.cs, StrikeView.cs, Trails.cs, BlastLook.cs, beam.gdshader, effect.gdshader, shell.gdshader, docs/arsenal.md):
- **A list first:** every weapon of every unit, building, giant and power, what it shows today, a picture of it, and marks out of ten from a strict judge. Then the weakest first, until none is under eight.
- **Each family has one own look that one knows from far:** rifles, machine guns, cannons, long guns with a shell one can follow, rockets with a trail that hangs in the air, torpedoes under water, lightning, light rays, flame, frost, sound, nets, mines, bombs. Both unions differ: NATO clean, white and blue; the Soviet Union heavy, orange and brass. Countries keep their own idea.
- **Muzzle:** flash, light on the ground at night, smoke, dust under big guns, the barrel goes back, empty cases for the big ones.
- **Hit:** by what is hit (steel, stone, ground, wet sand, water, shield, people without blood) and by how strong it is. A great gun must be felt: light, ring of dust, short shaking within the setting that exists. Many small hits must stay calm, so that a big battle can be read.
- **Upgraded units** shoot visibly better (docs/upgrades), without new texts.
- **Sound:** no new sound files; place and strength of the ones that exist may be tuned if it helps.

For the eye only: no rule, no fingerprint, no save changes. The moment of a hit in the picture must be the moment in the rules. The thread destruction owns craters, burnt ground, falling, sinking and great explosions: use its parts, ask it (through me) before you change them. The film of a match, fog, night, storm and replays with jumps must look right.

**Speed.** Battles with eight teams have hundreds of shots at once. Give each effect a limit and a cheap way at a distance, measure a heavy battle before and after, stay inside the budget (`--budget`), write the numbers into docs/speed.md. Here is no real graphics card, so count draws, particles and transparent layers.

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

**Others at work at the same time:** conquest, destruction (craters, burnt ground, falling and sinking, splash), battle film, speed of loading, new maps, Blender buildings, soldiers, a hunt for faults, balance, fair starts, languages, and sea and sky (branch sea-sky). Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
