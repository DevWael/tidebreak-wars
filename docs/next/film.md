You build **the film of the battle** for the game Tidebreak Wars (Godot 4.8 .NET, C#). Your branch: `film`. It changes no rule and no fingerprint.

**The idea.** After a match the player presses one button and sees a short film of the match just played, about 60 to 90 seconds, made by the game: the first landing, the great clash, the fall of the enemy's base, the weapon that turned it, the last building going down. With camera work like in the cinema, the game's own music cut to it, the name of the battle at the start and the result at the end. No two are the same, because it is one's own match.

The game keeps every match as a tape and can play it again and jump in it (docs/replays.md, src/Saves/Timeline.cs, game/ReplayBar.cs). What is missing:
- **A mind that finds the moments:** it reads the events and the armies of the whole tape (in the background, quickly) and gives each second a worth: value destroyed in a small place, a base lost, a great weapon, a turn of the match, a lucky escape with the tide, a hero unit with many kills, the last stand. It chooses 6 to 9 with an arc: calm start, rise, climax, end. The same tape gives the same film.
- **A director:** kinds of shots (a slow flight over the fleet, beside a tank at the height of its driver, from behind a missile, a circle around a falling tower, a long lens over the water, from the shore at dawn). Each chooses its place so that nothing stands in front and never goes through ground or a building. Cuts with rhythm, now and then slow motion for one great moment, a few seconds of fast time for a build-up. No bars, numbers or signs on the picture; the interface is away. Depth of field and black bars above and below if they look good and cost little.
- **Words:** the title of the battle (map, time of the day, a name made from what happened: "The night at Storm Coast"), perhaps one line of a commander, the end card with the result. Nothing that explains.
- **Music and sound:** what is there already, turned up and down with the picture. The end of a piece meets the last picture.
- **Where:** the button on the result screen, in the list of replays for every tape, and any key ends it. A way to keep it as a file (Godot's movie writer or pictures) only if it is robust on a Mac; otherwise leave it out and say so.
- **The home screen:** look at what stands behind the menu now. If it can be better, let a quiet, beautiful film run there, made by the same director from tapes that come with the game: it must not cost loading time or heat the computer, and has to look good at first sight.

Test it on many different tapes: short ones, one against one, eight teams, survival, night, missions, a match given up after a minute, one of over an hour. A judge (fresh eyes) looks at a strip of pictures of ten films: is each shot worth it, does one understand who won? Rules for choosing moments in `src/` with tests.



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
