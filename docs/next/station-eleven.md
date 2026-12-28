You make **the third campaign** of the game Tidebreak Wars (Godot 4.8 .NET, C#): five missions. Your branch: `station-eleven`.

**Why.** Station Nine and Station Ten (docs/missions.md) have a story one wants to tell somebody. Since then came giants, trains, mines, powers, frost, night, weather, new maps, new ships and aircraft, soldiers on ropes, faces that speak. No mission uses them yet.

**To do** (read docs/missions.md from the first to the last line, play the ten through the tests, then docs/commanders.md, docs/countries.md, docs/giants.md):
- **You lead Egypt.** Hatem Elgisrawy, who was the rival and then the friend, is the one at your side or the one you play for: decide what tells the better story. The rival comes from a country that had no part yet.
- **Five missions, each with one idea that no mission had,** and one surprise that turns it over in the middle. At least: one with a giant (first against it, or with it), one on Ember Island or Amber Estuary, one where weather or night is the weapon, one at sea or in the air, and an end that one remembers. Two with a base, three without.
- **The tone of the first two:** warm, dry humour, nobody is the villain, no real war, no politics, no faith. Respect for every country.
- **Few words.** One goal at a time, short lines, nothing to click away. The owner cut words again and again: write a line only if the mission is worse without it.
- **Each can be won by somebody who is new on Easy, and is a real fight on Admiral.** Every mission is won by the test player on every level in the time limit (as the ten are), and lost by one who does nothing.
- Voices: the lines have text and a face; which voice files are missing goes into the list in tools/sounds/voices/later/.
- A cover picture for each mission and for the campaign, in the manner of the first two.

Tell me the story in ten lines before you build it all; do not wait for an answer.

**Start** from origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you, without asking; your pull request goes to main. Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays alone against computers. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**The owner's words tonight: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**Texts.** Few words on the screen. No helper lines (docs/wording.md, rule 8): the owner dislikes every line that explains the screen. Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json (docs/languages.md; `python3 tools/languages.py` and `tools/check.py` say what is missing). The other eleven languages come from the languages thread after the join; missing texts there are no fault of yours. Arabic is read from right to left: look at it too.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock.

**Others at work at the same time:** trees and plants (branch nature), sea and sky, life in the world, balance, fair starts, characters of the commanders, a hunt for faults, languages, the film for the home screen, and four new ones: smooth, new-coast, station-eleven, interface. Talk to nobody but me. Keep your code in files of your own and changes in shared files small. The machine: 4 processors, 15 GB. One full test at a time.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
