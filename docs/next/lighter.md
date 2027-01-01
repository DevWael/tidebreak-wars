# Brief: the same picture for less

Read [rules.md](rules.md) first, then [../speed.md](../speed.md) (above all its last part, what 0.33 costs), [../smooth.md](../smooth.md), [foundations.md](foundations.md) and "Where the time of a picture goes" in [../long-run.md](../long-run.md).

Version 0.33 made everything live, and each package stayed inside its own limit. Together they cost the processor 0.1 ms in a base, 0.15 ms in a battle and 0.4 ms in a storm at night. That is nothing one sees, but three such versions are. The owner plays on an M1 Pro, with many units, on a screen of 3840 x 2160, and wants the looks of a large game at the speed of a small one.

1. **Measure first, and only believe what repeats.** Old and new in turns, at least six times, in the same order of scenes. A scene that runs first is colder and always slower: that misled the coordinating session once. `--weigh=town,fight,stormnight,war,late --headless --fixed-fps 60 --parts`, `--speedtest --heavy`, `tools/costs.py` for the graphics card. Write down the noise of each measure before you judge with it.
2. **Find the ten dearest things** of the processor and of the graphics card in a battle of 300, of 800, in the late game of eight players, and in a storm at night. Also what comes in bursts: the longest picture of each minute matters more than the average, for the owner saw the game stop.
3. **Take the largest first.** Ideas, none of them tried: what is far away or outside the picture needs no springs, no feet that stand, no dust; lamps far away could be one pool for each group; panels cost 0.4 to 0.7 ms and hardly change from one picture to the next.
4. **Nothing may look worse.** Same seed, same moment, two pictures, and where they differ a blind judge. No setting is changed behind the player's back.
5. **What brings nothing one can prove goes out again,** and is written down as tried.

**Goal:** the processor in `fight` and `stormnight` at least 15 % below 0.33, the longest picture shorter, and the graphics card not one look more. The budget in `game/Budget.cs` then gets limits for the processor too, so that the next version cannot lose it again, if that can be measured in a way that does not fail by chance.

**First sign of life:** the table of the ten dearest things with the noise of the measure, in `docs/lighter.md`. Tell the coordinating session the hash. This is for version 0.34.
