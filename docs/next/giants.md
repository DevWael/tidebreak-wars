You build **the giants** for the game Tidebreak Wars (Godot 4.8 .NET, C#): one for each union, the largest thing that has ever moved in this game. Your branch: `giants`.

**The idea.** Each side can raise one giant in a match. It is no larger tank (there is already the Colossus, docs/arsenal.md): it is a moving fortress many times as large, which walks through the sea itself. Everybody stops and looks when it comes.
- **NATO:** a white giant of the deep on long legs or a floating keep that stands up out of the water, calm and exact, with light, shields and drones.
- **Soviet Union:** a giant of riveted steel and furnaces that walks, breathes smoke, crushes what stands in its way and throws burning things.
You are the inventor: names, shapes, weapons and characters are yours. They must be original, no likeness to any known film, game or machine. Names in the style of the others in docs/arsenal.md.

**What makes it an event:**
- **It is built in the open, in parts,** at a dock or a pit of its own: a skeleton, legs, armour, the core. Everybody hears one deep sound when it begins, and the enemy can come and stop it. It costs so much that it is a decision, and it takes minutes.
- **It comes alive:** a wakening of some seconds with light and steam, water that runs off it, trees that bend, the ground that shakes with each step, waves around its legs, a shadow that falls over a base. At night its lights go over the land.
- **It has parts that can be shot off** one by one (a weapon arm, the shield, a leg: then it limps). So a battle against it is a story, and small units matter. Which part they aim at is decided by the units themselves, with no new clicks.
- **It has a weakness** that belongs to it and to the sea of this game: for one the ebb, for the other the flood, for example.
- **Its fall** is the greatest moment of the match: it takes ten seconds, crushes what lies below it, and the wreck stays as a place for cover or gold.
- Giants fight each other when they meet.
- Few buttons: it is led like any unit, with one special ability.

**In the rules:** in `src/Rules` in files of your own; way finding for something so large needs thought (it walks where ships and tanks go, over walls and small buildings; it must never get stuck). In the set-up of a match a switch "Giants" beside those that are there; decide what it stands at by balance and taste. Computers build it when it is worth it (Builder.Worth), lead it well, and know what to do against one: stop the building, come with many, use the sea. In survival it can be the last wave of a long night.

**Models** with Blender, in the way of docs/models.md, tools/blender and the branch `blender-buildings` (its newest state is in main in about an hour): these two are the show pieces of the game, so take time for them, with legs that are really set on the ground, turning parts, glow and wear. Look at them from the normal height, from near, at day and at night.

**Balance:** a giant wins no match alone: of matches in which one is built, 50 to 65% may be won by its owner. Both unions equally. A tick with eight giants stays in the limit.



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
