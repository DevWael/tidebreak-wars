# Hit and destroyed

**The owner's words, December 31, 2026:** "i think we need to work more around how the units and buildings looks while being hit and destroyed. the current doesnt look good". He plays at 3840x2160 and on a MacBook, mostly from the usual height, and knows Red Alert 3 well. The rules for all threads: [rules.md](rules.md).

This was made once already, with much care for how things fall: [destruction.md](../destruction.md), [firepower.md](../firepower.md), [weight.md](../weight.md), [great-moments.md](../great-moments.md). The movement is good. What one sees of it is not. Looked at with fresh eyes, on the pictures of those pages:

- **Fire** is a yellow lump with a hard edge, all lumps alike and of one colour. No white heart, no red and black rim, no light on what stands near.
- **Smoke** is a black scribble or a grey cotton ball, and gone too soon. No column stands over a lost tank or a burning factory.
- **Pieces** are flat black squares in the air. One cannot tell that this was a turret, a track, a wall or a roof.
- **A lost tank** is the same tank in dark brown, with a candle on it.
- **A unit that is hit** looks as before. From the usual height, in a crowd, one does not see who is hit, how hard, and who is nearly gone.
- **A building that is hit** has holes that one sees only from near. At half its health it must look half destroyed from the usual height, without its bar.
- **A building that falls** disappears in one beige cloud, and one misses the best second. What is left is a flat brown heap.
- **The ground** stays green beside all this.

## Two threads

| Branch | Has |
| --- | --- |
| `hits-units` | Fire, smoke, sparks, pieces and scorched ground **for all**, and then vehicles, soldiers, ships, aircraft and giants: hit, nearly gone, lost, wreck |
| `hits-buildings` | Buildings, turrets, walls, houses and bridges: hit by each kind of weapon, three states of damage, the fall, the ruin |

`hits-units` makes the common fire, smoke and pieces **first** and pushes them within its first two hours; it writes to `hits-buildings` when they are there. Until then `hits-buildings` works on the states of damage and on the fall itself, which need none of it. Only `hits-units` changes `effect.gdshader`, `Plumes` and `Effects.cs`; the other asks for what it needs.

## How

**By hill climb, with a judge.**
1. A fixed row of scenes, always the same: from the usual height and from near, by day and at night, one alone and in the middle of a battle of two hundred. Eight pictures close in time for each, because it is about movement.
2. Marks from 1 to 10 by a fresh judge who knows the best games of this kind and does not know what was changed: Do I see who is hit? Do I feel how hard? Do I see how much is left, without the bar? Is fire fire, and smoke smoke? Is the loss a moment? What stays? Can I still find my units in the battle?
3. The weakest mark first. Again, until all are at 8 or a round no longer brings anything.

**What good looks like**
- *The hit:* a bright point for a tenth of a second, sparks along the way of the shot, a small dark mark that stays on the thing until it is repaired. Each kind of weapon leaves its own: shell, rocket, flame, laser, lightning, ice. Great shots push, small ones patter.
- *What is left:* whole; scarred and smoking thinly; burning, with pieces missing. Three steps that one sees at once, also on a soldier's vehicle, a ship and an aircraft.
- *The loss:* the breath before, the blow, what flies away and can be recognised, the column of smoke that stands for a while. No two alike side by side. Small things stay small.
- *What stays:* a wreck with a shape of its own, open, with bent and missing parts, burnt out and not painted brown. A ruin with standing corners and beams. Ground that is burnt.

## Limits

- Only for the eye. No rule, no save, no match together changes, and the fingerprints stay the same.
- **A game without stops is the owner's first wish.** Nothing over 10 ms at once, nothing made while the picture is drawn, `tools/shaders.sh` says ALL SHADERS READY. The battle of 300 of the speed test costs at most 5 % more on High; on Low it is smaller and cheaper, not gone. Say what it costs.
- One must still find one's units: smoke stands beside and above the battle and goes thin over living units. No darkness over the screen, no strobes. "Bright flashes" and "Camera shake" off are respected.
- **No new sounds and no messages.** Lost units are silent, that was his wish.
- In the colours of the game: bright and a little hammy, not a grey film of a war. No blood.
- The paint of a player stays readable on what lives.

**First to me:** after the first judge, the sheet with the marks. Then after each round one sheet, before and now, because the owner wants to see it early. Pages: `docs/hits-units.md` and `docs/hits-buildings.md`. For 0.29.
