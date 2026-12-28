You give each computer opponent of the game Tidebreak Wars (Godot 4.8 .NET, C#) **the character of its commander**. Your branch: `characters`.

**Why.** The owner plays alone against computers. Ten commanders have faces, voices, names and tempers now, but all fight in the same way (docs/commanders.md: "How the computer plays does not follow the temper of its commander yet"). One should know after five minutes who is on the other side, without reading a name.

**To do** (look first at docs/commanders.md, data/commanders/commanders.csv, docs/arsenal.md, the computer player in src/Rules: Builder, Bot and what belongs to them):
- **A way to fight for each of the ten**, from who they are: what they build first, what they love, when and where they attack, how they use the tide, how they defend, what they do when they lose, and one habit that a player can learn and use against them. Write it down for each in a table first, in one or two sentences.
- **By leaning, not by script.** Characters are weights in the thinking that exists (Builder.Worth and what is beside it): no fixed lists, no line for a single type. They still answer what the enemy does, still use unlimited money, and never lock themselves in.
- **It must be felt:** measure for each commander the share of what they build, the time of the first attack, attacks by sea, land and air, and prove that the ten differ clearly. Then watch matches (`--diary`, docs/hunt.md) and say in a sentence what one saw.
- **As strong as before.** On each level each commander wins within 3 points of today against the same opponents (docs/threads.md rule 6: at least 200 matches for each country), on small and big maps, with and without unlimited money. A character that loses is wrong and needs another idea, not hidden help.
- **What they say fits:** the lines exist; only choose better when a line fits what they do. No new spoken lines.
- **A switch** is not needed. Missions keep their own plans.

Matches change once, so the fingerprint changes once: say so in the pull request. The thread `balance` tunes the countries at the same time: take its newest state (origin/balance) before you measure, and keep your numbers apart from its.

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

**Others at work at the same time:** conquest, new maps, Blender buildings, soldiers, sea and sky, shots and hits, a hunt for faults, balance, fair starts, languages, and life in the world (branch living-world). Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
