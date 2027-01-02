# Rules for every thread

**Start** from the newest origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you. Set up with `tools/cloud_setup.sh`, then `. /opt/tidebreak/env.sh` in every shell. Read docs/threads.md, docs/wording.md, docs/rules.md, docs/saves.md, docs/countries.md (Respect), docs/design-system.md, and the page of your subject. Your work gets a page of its own in docs/.

**Taste:** Red Alert 3 is the taste, never the source: no names, looks or sounds from it. The owner plays against computers, and with friends in the same house. He wants: easy to understand at once, no annoying clicks, hits that feel strong, few messages (no cards, no news that makes noise, lost units are silent), short simple words.

**The owner's words: "I need you to impress me. Go wild."** It must be something one wants to show to a friend. Do not stop at the first version that works: look at pictures of it as a strict judge who knows the best games of this kind, repair the weakest thing, and again. But it stays easy to understand, quick and fair.

**Texts.** Few words. No helper lines (docs/wording.md, rule 8). Every new text goes through T(), N() or P() and gets an Arabic line in game/languages/ar.json. Persons speak Egyptian, the game itself simple Standard Arabic, written for the moment and never word for word (docs/arabic.md). The other eleven languages come from the languages thread. Look at every page in Arabic too.

**Must hold:** saves, replays, matches together, fog, 2 to 8 sides, every speed of the sea. Nothing on the thread that draws may take longer than 10 ms at once (docs/smooth.md): the owner's first wish is a game without stops. Measure the time of a tick with eight computers. If the matches of before change, say so, with the reason.

**Decide by yourself,** write the decision down, never wait for an answer. If the permission system blocks something, do not work around it, tell me. Keep your code in files of your own and changes in shared files small.

**The machine:** 4 processors, 15 GB. Split long measurements and run them side by side, but never beside a test of the drawn game. When your code uses a part of .NET that the game did not use before (the web, XML, …), run `tools/publish_check.sh` at the end: players get only what stands outside src/Holder/not-shipped.txt. While you work run only the parts you touch (`tools/parts.py FOLDER PART`), and the rules tests of your subject.

**Git.** Only your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or texts. GitHub only through `gh api` (REST).

**Quota:** at most two sub-agents in all, one of them as the fresh judge at the end. Few and short messages.

**At the end:** the newest shared branch merged in, the parts you touched pass, `tools/check.py` names only missing texts in the eleven languages, your page with two or three pictures. No pull request and no full test: send me (your parent session) the hash, what a player will notice, and what is not reached or not proven. I join, test and merge.

**History:** pull requests are never squashed (the owner, Dec 31). Each commit you make stands in the public history for good: one thing per commit, a line that a stranger understands, the owner's name as author, and no line about tools or sessions.
