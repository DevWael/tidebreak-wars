# No stop at all, and a lighter battle

For version 0.35. Read [rules.md](rules.md) first, then [../lighter.md](../lighter.md), [../smooth.md](../smooth.md) and the end of [../speed.md](../speed.md) ("What version 0.34 costs").

The first wish of the player is a game without stops. 0.34 made the slowest pictures a third quicker and a late match of eight a third lighter. Two things are left.

1. **While a match saves itself it stands still** for up to a tenth of a second, every three minutes. Find out what part of it is really needed at one moment, and spread the rest: copy in pieces between ticks, copy only what changed, or write from a copy that the picture already has. A save must stay whole: one moment of the match, equal to what it is now, byte for byte where the order is fixed. Goal: no picture takes longer than 10 ms because of it, in a war of 2,000 units and buildings. Quick save and the save at the end of a match count too.
2. **An ordinary battle asks as much as in 0.33,** because people, land and clear battles used up what was saved. In a battle of 220 and in one of 800 units are the dearest row, then panels (bars over units first). Goal: a quarter less in both, measured with everything joined, side by side with 0.34.
3. **Clean-ups.** What does one picture still ask memory for, and who? Halve it in a battle.
4. **The beginning of a match.** List every picture over 10 ms in the first 60 seconds of a real match against seven computers, with its cause, and repair what can be repaired.

**How to measure:** always start the game with the settings of `tools/play.sh` (`DOTNET_TC_QuickJit=0 DOTNET_GCGen0MaxBudget=400000`), old and new side by side, started in the same moment, six times. Started bare, both versions are slower and the difference looks different: this mistake was made on January 1.

**Nothing may look different.** Pairs of pictures as in lighter.md, old against old as the measure. Saves, replays and matches together stay as they are.

**First sign of life:** the table of what one save does, in ms for each step. Your page is `docs/lighter-two.md`.
