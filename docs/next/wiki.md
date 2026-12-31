# Brief: the wiki of the game

Read [rules.md](rules.md) and [../wording.md](../wording.md) first. The owner wants a wiki for players, in the way of the wiki of Red Alert 3: a page with drawings and some writing for each unit, each building, each weapon, each army, and so on. Only the way such a wiki is built is the model: no text and no picture comes from there.

**Where:** the folder `wiki/` in this repository, in the form of a GitHub wiki (flat Markdown files, `Home.md`, `_Sidebar.md`, `_Footer.md`, pictures in `wiki/images`, links by page name). The wiki section of the repository is off and this machine cannot write to it, so `tools/wiki.sh` puts the folder there when the owner runs it on the Mac: it clones the wiki, copies, shows what changes, asks, pushes. It says in plain words what to do when the wiki is off or has no first page yet.

**Written by a tool, with a hand-written part.** `tools/wiki.py` makes each page out of `data/game/*.csv` and the text of the game, so numbers are never wrong after an update; what a person writes lies in `wiki/words/NAME.md` and is put in. `python3 tools/wiki.py --check` says which page is old and which word file is missing. Add it to `tools/check.py`.

**Pages**

| Page | What stands there |
| --- | --- |
| Home | One great picture, what the game is in five lines, ways into everything |
| The sea | The tide clock, what floods and when, what it means for each kind of unit |
| Both unions, ten countries | Story, colours, commander with portrait and character, the two advantages, own units, own big weapon, how to play them and against them |
| Each unit | See below |
| Each building and defence | The same, with what it makes and what it needs |
| The eleven big weapons, giants, powers of the commander, special abilities | What it does, how one sees it coming, what helps against it |
| Coasts | Picture from above at low and high water, start places, what decides there, wild land |
| Ways to play | Matches, teams, survival, missions, the war for the coast, daily challenge, walking island, together in one house, replays, armoury |
| First match, tips for later, keys, mouse, controller, questions | For somebody who has never played |
| Lists | All units with price, strength, speed, sight, side by side; what beats what |

**A page for a unit** has, in this order: a box at the right with a picture, army, price, time, strength, speed, sight, weapon with its reach, where it is made and what it needs; one line that says what it is; a **picture from the game** near and in battle; a **drawing**: side, front and from above with fine lines on dark blue paper, like a plan of an engineer, with length and width in m; *What it is* (two or three short paragraphs, a bit of its story and look), *How to use it*, *What beats it and what it beats*, *At low and at high water*, *Its special ability*, *Good together with*. Short sentences, friendly, no praise.

**The drawings** come from our own models: Blender or the game draws the edges of the shape (three views, the same scale for each kind), and a tool puts paper, frame, name and measures round it. Make one good one first, look at it, then all.

**Pictures:** WebP or JPEG, at most 1600 wide, about 100 KB each, all together below 60 MB. Use `tools/portraits.sh`, `tools/near.sh`, `tools/range.py`, `tools/look.sh`. The sheets of the thread *inspection* may help: look at its branch.

**First sign of life:** Home, one country, the Halberd, the Bastion and the Harbour Command, complete, as one picture of how GitHub shows them (`wiki/images/first.jpg` and the five pages). Tell the coordinating session the hash, then go on with the rest and push after each group. What is a guess is not written down as a fact; numbers come from the tables only.
