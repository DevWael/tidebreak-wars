You make **the screens of the game Tidebreak Wars one piece** again (Godot 4.8 .NET, C#). Your branch: `interface`.

**Why.** The menus and the battle screen were judged and polished once (docs/ui-review.md). Since then many threads added pages and keys: missions, film, replays, daily challenge, survival, harbour, powers, upgrades, giants, weather, night, controller, languages, places and colours, the war for the coast. Each is good alone. Together they are many doors, and new art stands beside old panels.

**To do:**
- **See all of it first:** one picture of every page and state (tools/shots of the self-test, English and Arabic, normal and largest letters, 16:10 of a Mac and 16:9). Put them side by side, and walk the ways as a player: from the start of the program to a match in how many clicks? What does one find only by chance?
- **The first screen:** the way into a match must be clear at once, and the great new things (war for the coast, missions, film) must make one curious, without a wall of buttons. New models and faces may show themselves there.
- **The set-up of a match:** what one changes every time in front, the rest behind one key. Map, enemies, places and colours in one view.
- **In battle:** the build menu with its many tabs and items, the powers, the unit card. Clear at a glance, pictures that fit the new models, nothing that jumps, nothing that covers the battle.
- **One hand:** the same distances, letters, colours, sounds of keys, the same way back, the same place for the same thing, quick and small movements.
- **Rounds with judges** as in docs/ui-review.md: three fresh judges for each round, with the same brief and the same kinds of pictures, until two rounds bring nothing more. The number is not the aim; the list of what they notice is.

**What the owner wants, from his own words:** no helper lines and nothing that explains the screen; no cards and news that pop up; few words; power as a bar and money at the right above the build menu, as they are now; the Arabic look and its letters stay, he likes them. What he has asked for stays (docs/wording.md, docs/threads.md). When in doubt, take something away.

Every page must still work with mouse, keys, controller, and in twelve other languages, two of them from right to left. Show me the first screen and the set-up early, before and after.

**Start** from origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you, without asking; your pull request goes to main. Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays alone against computers. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**The owner's words tonight: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**Texts.** Few words on the screen. No helper lines (docs/wording.md, rule 8): the owner dislikes every line that explains the screen. Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json (docs/languages.md; `python3 tools/languages.py` and `tools/check.py` say what is missing). The other eleven languages come from the languages thread after the join; missing texts there are no fault of yours. Arabic is read from right to left: look at it too.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock.

**Others at work at the same time:** trees and plants (branch nature), sea and sky, life in the world, balance, fair starts, characters of the commanders, a hunt for faults, languages, the film for the home screen, and four new ones: smooth, new-coast, station-eleven, interface. Talk to nobody but me. Keep your code in files of your own and changes in shared files small. The machine: 4 processors, 15 GB. One full test at a time.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
