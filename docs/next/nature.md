You make the **nature** of the game Tidebreak Wars (Godot 4.8 .NET, C#): trees, bushes, plants and rocks. Your branch: `nature`.

**Why.** Vehicles, ships, buildings, soldiers, sea and sky were all made new. The trees were not: seen from near, their crowns are now the weakest thing in the picture, and they stand in every picture of every map.

**To do** (look first at game/Scenery.Trees.cs, game/Scenery.cs, game/scenery.gdshader, game/Terrain.cs, tools/blender, docs/models.md, docs/maps.md):
- **Trees one knows at a glance:** palms, mangroves with their roots in the tide, pines and birches of the north, olive, plane, acacia, bamboo, dead wood. For each map those that really grow there. Several shapes of each kind, young and old, so that no wood looks stamped. Crowns with depth, light through the leaves, calm colours that leave the units easy to see.
- **The ground between:** bushes, reeds, grass in tufts, ferns, flowers in few places, fields and gardens near houses, driftwood and seaweed on the line of high water, rocks that belong to their coast.
- **They live:** wind that goes through a wood in waves, stronger in a storm and under a helicopter; leaves wet after rain, snow where the map has it; what stands in the tide gets wet and dries.
- **War touches them:** trees fall away from a blast or under a tank, burn, stand black afterwards; crowns lose leaves. Use what is there already (docs/destruction.md) and make it look right with the new trees.
- **From far, too:** the usual height of the camera counts most. A wood must read as a wood, not as noise, and never hide a unit more than it does today.

For the eye only: where trees stand, what they block and hide, and the fingerprint of a match stay as they are.

**Speed.** Trees are the most numerous thing on a map. Few draws for each kind, simpler shapes at a distance without a visible jump, shadows only where they are seen. Count draws, triangles, memory and loading time before and after on Great Delta and Storm Coast, stay inside the budget (`--budget`), write the numbers into docs/speed.md. Loading was just made much faster (docs/quick.md): do not lose that.

**Start** from origin/claude/wonderful-faraday-rx0das: it is main with what comes next. Take newer states of it whenever it suits you, without asking; your pull request goes to main. Read docs/threads.md (rules for all threads; your work is new and has no point there yet, so describe it in a document of your own and leave docs/threads.md to me), docs/wording.md, docs/rules.md, docs/saves.md, docs/teams.md, docs/economy.md, docs/countries.md (Respect), docs/arsenal.md. Set up with tools/cloud_setup.sh.

**Taste:** clear, warm, a little larger than life, like the best strategy games, but never copied from one. Make every model yourself with tools/blender; take nothing from elsewhere.

**Must hold:** works with saves, films, replays with jumps, fog, night, storm, snow, every sea speed and all maps, the new ones too. No new texts on the screen.

**The owner's words tonight: "I need you to impress me. Go wild."** So this must be something one wants to show to a friend. Do not stop at the first version that works: make it, look at pictures of it as a strict judge who knows the best strategy games, repair the weakest thing, and again, until you are proud of it. But the game must stay easy to understand, quick and fair.

**The owner is busy and may be asleep.** Decide everything by yourself, write the decision down in your document, never wait for an answer. If the test only fails at "at a higher speed of the game everything is faster" or in the part `saves` by a time limit, run that part alone: they measure by the clock.

**Others at work at the same time:** conquest, new maps, soldiers, life in the world (people, boats and animals; talk to nobody, but leave these to it), sea and sky, shots and hits, a hunt for faults, balance, fair starts, languages, and characters of the commanders (branch characters). Keep your code in files of your own and changes in shared files small.

**Rules.** Work only on your own branch, commit and push often. Author's name and email from `git log -1 --format='%an%n%ae' origin/main`. No Claude attribution, no session links, no model names in commits, code or the text you write for the pull request (a footer that GitHub adds by itself is known; keep it out of commit messages). Simple English. GitHub only through `gh api` (REST). Save quota: two or three sub-agents in all, one of them as the fresh reader at the end. Keep your rules in files of your own and changes in shared files small. Split long measurements and run them side by side, but not beside a test. A test that waits for a match must also stop when `match.Winner >= 0`. You need not wait for the owner's approval for normal steps; if the permission system blocks something, do not work around it, tell me. Merge main when I tell you.

**At the end:** newest main merged, tools/test_all.sh ALL PASS, docs, one pull request with two or three pictures. Report its number, the tested commit and tree, and what is not reached or not proven to me (your parent session). I merge.
