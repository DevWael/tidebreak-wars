You give the ten enemy commanders of the game Tidebreak Wars (Godot 4.8 .NET, C#) **their faces**. Your branch: `faces`.

**Why.** Each country has an invented commander with a name, a character and lines (docs/commanders.md, data/commanders/commanders.csv, lines.csv). They speak on the loading screen, in the match, on the result, in the story missions and in the new campaign on a map (docs/next/conquest.md). But where their face belongs there is only a flag with three stars. The place is ready: a file `game/assets/commanders/<country>.webp`, upright, with the face in the upper part, and every card shows it (game/CommanderFace.cs). The story missions have people of their own too (docs/missions.md: Hatem, Gleb, Henning and others): give the most important ones a face as well, if the cards can show it.

**To do:** ten portraits, and the people of the missions, all made by us with Blender or drawn by code. No picture from outside, no picture generator, nobody who looks like a real person. One style that fits the game: strong shapes, painted light, a little larger than life, like the heroes on the box of a good strategy game. Decide for a style that you can master: stylised busts with clear planes and good light are better than half realistic faces. Render large with a real path tracer, with rim light in the colour of the union, a background that tells of the country (sea, desert, snow, harbour) out of focus, uniform with rank and one thing that belongs only to this person.
- The character must be seen: who is proud, who jokes, who is cold. Women and men as the table says, of different ages and builds.
- **Respect** (docs/countries.md) above all: every one is somebody one would like to meet. No caricature, no cliché of a people, no real medals or party signs.
- **They live a little:** two or three expressions each (calm, content, angry or beaten) that the cards choose by the line, a slow breath or a blink if it costs little.
- Judge strictly, with fresh eyes, beside the tanks of the game. Faces are the hardest thing there is: if after honest tries they still look like dolls, find another way (seen from the side against the light, half in shadow, a painted poster look) until they are good. A weak face is worse than a flag.

Show one page with all of them and each card where they appear, also in Arabic and with the largest letters.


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
