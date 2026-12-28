You make **destruction** in the game Tidebreak Wars (Godot 4.8 .NET, C#) worth looking at. Your branch: `destruction`. Everything here is for the eye only: the rules, the fingerprints, saves and the balance stay exactly as they are.

**The idea.** Today a building or a ship blows up and is gone. From now on things break like things.
- **Buildings** show damage in steps (cracks, holes, fire, a leaning chimney) and fall by their kind: walls fold, roofs sink in, a chimney topples to one side, a tank farm burns, a power plant ends in arcs of light, a dome bursts, a crane falls into the harbour. Dust rolls along the ground and out over the water. Rubble stays for a while.
- **Ships** list, break in two, stand on end, go down with foam and air bubbles, and leave burning oil on the water that drifts and lights the waves at night. In shallow water something of the wreck still looks out, and the ebb shows it.
- **Vehicles** throw turrets, wheels and doors. Tanks stop with smoke and then cook off. Aircraft come down in a spiral with a trail and plough into land or sea.
- **Trees** fall and burn, walls and fences break where they are hit, bridges drop their spans, glass flies from houses.
- **The ground remembers:** craters that fill with water when the sea comes, burnt earth, tracks of heavy vehicles that the tide washes away, splashes and rings on water, snow that melts around a fire.
- **The great weapons** (docs/powers.md, the strikes in game/*Strike.cs, NuclearBlast.cs) get what they deserve: a shock wave that bends trees and pushes water, light that throws hard shadows, a cloud that stays, a ring in the clouds. Each one is known at once by its look.
- The camera may shake a little for the near and large ones, with a setting that switches it off (look first: something may be there). Mind people who do not bear flashes: no fast flicker.

The owner said early that hits should feel **stronger**, but that small hits on things must not cover what one needs to see, and that sounds of every lost unit are annoying. So: the small stays small and clear, the large gets large. A battle of 200 units must stay readable from the normal height.

**Money for it:** a frame has little room (docs/speed.md, game/Budget.cs). Few draw calls: many pieces in one MultiMesh with the movement in the shader, pools that never grow, an upper limit for everything at once, less far away, all of it by the graphics levels. Pieces come from the models themselves when they are loaded or are cut ahead by a tool, so that each building breaks into itself and new models need no line. Works with fog: who does not see it learns nothing. Works with replays, pause, game speed, and a loaded save shows craters or not, as you decide. Measure before and after with the heaviest battle.

Show it with short film strips (six pictures of one collapse in a row) for each kind.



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
