You make **the computer opponent of Tidebreak Wars think** (Godot 4.8 .NET, C#). Your branch: `clever`. The rules for all threads: [rules.md](rules.md).

**Why.** The owner: "The intelligence should be the key." "Don't put an up to limit, let the computer decide." The ten commanders have characters now, remember how you play, and use unlimited money. But they still win by more, seldom by better. A person should lose to Admiral and say: that was clever.

**First look, then build.** Watch ten matches of Hard and Admiral against a pilot and against each other (`--diary`, docs/hunt.md). Write down the twenty most stupid moments, with the minute, and order them by how much they cost. Repair from the top. The list and what became of each goes into docs/clever.md. That list is worth more than any idea below.

**Ideas, if the list agrees:**
- **The sea as a weapon.** Attack so that the water closes behind or opens before them. Never be caught by the Flood on the flats. Boats and tanks arrive at the same moment, from two sides.
- **A feint.** A small group shows itself, the large one comes where you have looked away. Only when it pays, and never against a newcomer.
- **Armies that live.** Break off a fight that is lost, repair, come back with what beats it. Hurt units go home. Nobody walks one by one into the guns.
- **What hurts.** Trucks, refineries, power, the one tower that holds a line: choose the target by what the enemy loses, not by what is near.
- **An answer.** Look at what the enemy builds, and have the counter two minutes later.
- **Allies of the player** do the same, and attack when he attacks.

**Must hold:**
- **No cheating.** They know only what their side has seen (`Bot.Scouting`), and never ask `IsCopy`. No hidden money, no hidden damage.
- **Each level feels right.** Easy and Medium stay as strong as today, within 3 points: they get only what looks less stupid. Hard a little stronger. Admiral as clever as you can make him.
- Weights in the thinking that exists (`Builder.Worth` and what is beside it), no fixed lists and no line for a single type. The ten characters stay ten: the test that tells them apart (docs/characters.md) must still pass.
- Measured as in docs/threads.md rule 6: 200 matches for each change that counts, each match with and without it. What brings nothing goes out again.
- The time of a tick: thinking is spread over ticks. No tick over 40 ms in a match of eight with 1,000 units that was not there before (docs/smooth.md).
- Missions keep their plans; the 30 missions stay winnable on every level.

**Others beside you:** balance (numbers of units and countries, and the opening: third extractor earlier brought +8 points on Hard; the opening is theirs, tell me if you need it), smooth (rules `Map`, drawing), station-twelve, war-plan, hunt, one-game.
