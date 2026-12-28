You **hunt faults** in the game Tidebreak Wars (Godot 4.8 .NET, C#). Your branch: `hunt`.

**Why.** Within two days very much came into the game at once: eight players, places to capture, weather, night, survival, replays, saves, walls, mines, soldiers in houses, transports, upgrades, powers, king of the harbour, the daily challenge, ten missions, controller, thirteen languages, and soon giants, destruction, films and a campaign on a map. Each was tested for itself. Nobody has tried them all together, and the owner is the only one who plays by hand. You are the player who finds it before the owner does.

**How:**
1. **Machines that play:** thousands of matches of computers with everything switched on in random mixes (map, players, teams, countries, levels, money, sea, hour, weather, places, giants when they come), in the match tool, side by side as the processors allow. After each tick or each hundred: rules that must always hold (nobody stands in a wall, health never above the full, money never below zero, no unit without an owner, nobody stuck for minutes with an order, no match without an end, no computer that stops doing anything, the same seed gives the same match, a save at any random moment goes on in the same way, a replay ends as the match did). Write such a tool into src/SpeedTest and keep it: it is worth more than each fault it finds.
2. **Hands that click wildly:** in the self-test a player who for a long time does random but sensible things with the mouse, keys and controller in real matches and all menus: opens and closes, builds, sells, loads while something else opens, changes language, size and settings in the middle. No exception in the log, no window that cannot be left, no text that is cut or lies over another, no key without an effect.
3. **Eyes:** play one match of each kind from start to end by the picture (a picture every half minute), as somebody who sees the game for the first time and likes Red Alert 3. What is confusing, ugly, too slow, too loud, not logical? Compare with docs/ui-review.md and docs/wording.md.
4. **Repair** what you find when the repair is clear and small, each with a test that fails before. What belongs to a thread at work, or is a matter of taste, comes as a list to me, most important first, each with the way to see it.

Do not repair by removing. Give me a pull request after the first ten or so repairs and go on after that. Look first at what the player meets most: a match with bases against one to three computers on the big maps, at Medium to Admiral, with unlimited money too, 20 to 60 minutes long; its speed at the end of such a match; saving and loading in it.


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
