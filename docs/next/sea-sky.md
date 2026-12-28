You make **the sea and the sky** of the game Tidebreak Wars (Godot 4.8 .NET, C#) so beautiful that one wants to stop the battle and look. Your branch: `sea-sky`.

**Why.** The tide is the idea of this game: every few minutes the sea takes the shore and gives it back. The player looks at water and wet ground all the time. Models, giants, destruction and films are new or being made; the sea and the light over it must be as good.

**To do** (look first at what is there: game/water.gdshader, wave.gdshader, ground.gdshader, Terrain*.cs, Sailing.cs, WeatherView.cs, NightView.cs, docs/speed.md):
- **The tide one can feel.** The edge of the water runs up the beach in tongues and slides back, foam stays and dissolves, sand is dark and shining where the water was and dries slowly, small pools and rills stay behind at low water, a line of weed and shells marks the last high water. When the sea comes, it fills channels first. It must fit the exact level of the rules: what looks dry is dry, what looks deep is deep.
- **Waves.** Long swell far out, breakers over shallow ground and against cliffs, walls and forts, spray in a storm, calm in lagoons. Colour from depth: sandbanks and reefs seen through clear water, dark deeps. Sun glitter by day, a path of moonlight at night, lights of the base mirrored in the wet.
- **Things in it.** Tanks and walkers wade with rings and splashes, ships cut it (the bow waves are new, keep them), rain draws rings.
- **Sky and light.** Slow shadows of clouds over land and sea, a warm low sun in the morning and evening if the clock of the match allows it for the eye only, storm light with far lightning, mist over the water at dawn. Gulls that fly up when guns fire near. Nothing may hide units or make the colours of the sides unclear.
- **Settings.** What costs time belongs to the picture settings that exist (low, middle, high), with a good look on low too.

For the eye only: no rule, no fingerprint, no save changes. The film of a match, replays, fog, all ten maps and the maps in work (Ember Island), night and storm must look right with it.

**Speed.** This is the danger of your work. The owner plays on a Mac, and here is no real graphics card. So count what can be counted: texture reads and instructions of the shaders, triangles, draws, transparent layers over each other; stay inside the budget (`--budget`), write the numbers before and after into docs/speed.md, and give each costly thing a cheap way at a distance.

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

**Others at work at the same time:** conquest, destruction (craters, burnt ground, falling and sinking, splash), battle film, speed of loading, new maps, Blender buildings, soldiers, a hunt for faults, balance, fair starts, languages, and shots and hits (branch firepower). Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
