You build **the war for the coast** for the game Tidebreak Wars (Godot 4.8 .NET, C#): a campaign without end for one player, on a living map. Your branch: `conquest`.

**The idea.** From the home screen one opens a beautiful table map of an invented coast: islands, straits, harbours, ice in the north. It is cut into about 16 to 20 regions. Two to four powers hold them, each a computer commander with a face, a country and a character (docs/commanders.md). The player begins with one or two regions and wants the whole coast. Each round: choose a region beside one's own and attack it, or defend one that is attacked. That opens a real match on one of the game's maps, with the hour, the weather, the sea and the opponents that belong to that region. Win it and the region changes its colour on the map, with a moment worth looking at.

**What makes it more than a list of matches:**
- **Regions give something** one feels in the next match: a shipyard town starts you with a ship, an oil field with money, a fort with walls, a radar island with sight, an airfield with aircraft. Few, clear, each with one sign.
- **The other powers move too.** They attack each other and you, make peace with nobody for free, and the weak ones are swallowed. The map tells a different story each time. Everything is drawn from one seed, so that it can be tested.
- **Commanders remember.** Who lost two regions to you speaks otherwise the third time. The last region of a power is its capital: a harder match with a stronger base.
- **It grows with the player:** the level rises quietly with success and falls after losses, starting from the level that the player chooses. A lost match costs a region or nothing, never the whole war.
- **Length:** a whole war takes 8 to 15 matches, and each match can be resumed. A war can be left at any moment and goes on where it was. One saved war at a time is enough, and a new one can begin when it is over or given up.
- **The end:** a finale worth the way, with the map in the colours of the player and the story of the war in a few pictures or lines: who fell when.
- Fights that the player does not take part in are decided by rules in a moment, with armies of a power that one can see on the map.

**Respect** (docs/countries.md): the coast is invented, no real country's land is taken. The powers are commanders with their forces.

**The map is the star:** drawn or modelled by us in the look of the game, with moving water, small ships, weather over the regions, the light of the hour, lit harbours at night. It must read at once: whose is what, where can I attack, what do I get. Rules in `src/` without Godot, with tests; whole wars played by computers in a tool, to measure length and fairness and to show that no war gets stuck.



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
