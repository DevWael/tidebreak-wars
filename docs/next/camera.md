You make **the camera** for the game Tidebreak Wars (Godot 4.8 .NET, C#): a photo mode. Your branch: `camera`.

**Why.** The game is beautiful now, and the player sees it only from above and in a hurry. A photo mode lets him stop a battle at its best moment and take a picture that he shows to friends.

**To do** (look first at docs/film.md, docs/sea-sky.md, docs/nature.md, docs/interface.md, docs/replays.md, game/Battle.Camera.cs, FilmDirector.cs, the pause screen, WeatherView.cs, NightView.cs):
- **The way in:** one key and one small sign in the pause menu and in the bar of a replay. The match stands still, all panels go away in one breath, and the camera is free: fly with the keys and the mouse, up to the height of a soldier's eye and round a unit, never through the ground or into a wall. A controller works too. Esc brings back exactly the view from before.
- **A few things to turn, each at once visible, as small signs in one thin row that hides when nothing is touched:** how near (zoom of the lens), what is sharp (click on it) and how soft the rest is, tilt, the hour of the day, the weather, light and colour in six looks with a small picture each, dark edges, two bars as in the cinema. Words only where a sign is not clear.
- **Move time a little:** a step forward and back in the last seconds, from the replay that is kept anyway, or slowly on, so that one catches the explosion.
- **The picture:** saved with one key in the pictures folder of the system, at the size of the screen or twice as large, without any sign on it; a flash and a small copy that flies into the corner. A click on it opens the folder.
- **Units pose:** a click on one near the camera lets soldiers look at the camera or salute (docs/soldiers.md has the moves). Only if it is easy to understand.
- **Nothing changes the match:** hour and weather are only for the eye and go back afterwards; the fingerprint is the same with and without it; not in a match over a network, except in its replay. The fog of war stays: nobody uses it to spy. In a replay the eyes of the replay count.
- Take twelve pictures with it yourself on all maps and by day, dusk, night, rain and snow, choose the best six, and repair what looks bad from near on the way (tell me what you leave).

Show me early: the first three pictures that you are proud of, and one of the row of signs.

**Start** from origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you, without asking; your pull request goes to main. Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays mostly alone against computers. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**The owner's words: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**Texts.** Few words on the screen. No helper lines (docs/wording.md, rule 8): the owner dislikes every line that explains the screen. Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json (docs/languages.md; `python3 tools/languages.py` and `tools/check.py` say what is missing). The other eleven languages come from the languages thread after the join; missing texts there are no fault of yours. Arabic is read from right to left: look at it too.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock.

**Others at work at the same time:** balance, fair starts, characters of the commanders, a hunt for faults, speed (smooth), languages, the film for the home screen, new-coast, interface, together (matches over a network), first and last (the start and the end of a match), and four new ones: weight (how things move), camera (photo mode), sharp battles, wild land (great events of the maps). Talk to nobody but me. Keep your code in files of your own and changes in shared files small. The machine: 4 processors, 15 GB. One full test at a time.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
