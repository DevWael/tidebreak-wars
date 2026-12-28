You make **the ships and the aircraft** of the game Tidebreak Wars (Godot 4.8 .NET, C#) anew with Blender. Your branch: `fleet`.

**Why.** Buildings and vehicles have new models already or get them now (docs/models.md, tools/blender; the branch blender-buildings holds the 28 newest vehicles as examples, among them the Turtle and the Sun Chariot). Ships and aircraft are next, and the sea is the heart of this game.

**To do:**
- **All ships** of both unions and the countries (tools/models/ships.py, ships_countries.py, transports.py, fighter_submarine.py and what else swims), the largest first, then **all aircraft** (flyers.py, flyers_countries.py, stealth.py, drones.py). Those that already come from tools/blender stay, unless they look weak beside the new ones.
- Follow docs/models.md: a silhouette that says what it does, three sizes of form, one strong idea for each (what the horns are for the Longhorn), the colour of the side in one to three large fields, something that turns or glows. Ships need decks worth looking at from above: turrets, cranes, hatches, rails, masts, bridges with lit windows at night.
- **Keep** footprint, height, waterline, places of guns, pads, doors and berths, and what the rules know. As many tubes as shots.
- What the ships do on the water belongs to it: bow wave, wake and a slight roll that fit the new hulls (look what is there first). Navigation lights at night.
- New portraits for all.

The Blender thread makes the rest of the buildings at the same time and keeps kit.py, details.py and paints.py: your shapes go into files of your own. A thread `destruction` lets every model break into its own parts by itself; look at one ship that sinks and one aircraft that falls with your models when that is in. Report "ready up to COMMIT" after each group of about ten, so that I can take them early.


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
