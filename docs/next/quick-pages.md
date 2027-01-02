# Every page opens at once

For version 0.38, found by the owner on his Mac (M1 Pro), January 2, 2027. Read [rules.md](rules.md) first, then [../smooth.md](../smooth.md), [../quick.md](../quick.md) and [../pages-two.md](../pages-two.md).

**What he sees:** on the home page he presses an entry on the left. The game hangs for a moment, then the page is there. Back, and another entry: it hangs again. A page that was open before comes at once. So it is the first time of each page that costs.

1. **Measure it first, page by page,** from the press to the first picture, in a fresh program: every entry of the home page and every page that is one press further (set-up, campaigns, missions, survival, daily, Conquest, rivals, play together, saves, replays, armoury, medals, settings and each of its parts, own name). First time and second time. Say for each where the time goes: code that .NET translates for the first time, pictures and models from the disk, models that are made into a picture, text and letters, the layout, shaders, files that are read or added up. The same with the program as the owner starts it (`tools/play.sh`: what it builds and how it is translated there) and as a download. The cloud has no graphics card, so count what a real one would do at first use too.
2. **Nothing may stand still.** The goal: from the press to the first picture of the page at most 50 ms of work here, and no single picture above 16 ms in the first second after it. A page shows its frame and its words at once; large pictures come in softly when they are there, in their place, so nothing jumps.
3. **What to do about it,** in this order: do less; do it beside the drawing; do it earlier, while the player looks at the home page and does nothing (`Ahead`, `Rehearsal`, `Ahead.Rest.cs` are there), the page under the mouse first; keep what was made. Beware of the other end: the home page itself must come as quickly as before and stay smooth, its film too, and the memory must not grow by more than 100 MB.
4. **The way back** to the home page is as quick, also the first time, and also after a match.
5. **With the keyboard, the controller and the mouse,** in English, Arabic and one language with thousands of letters.
6. **A test that holds it:** a part `pages-quick` opens every page for the first time in a fresh program and counts the work of each in numbers that do not depend on the load of the machine, as far as that is possible; the time itself with a wide limit.

**The page:** a chapter in `docs/smooth.md` with a table: first time before, first time now, second time.

**What the owner should do** to see it: one command that writes those times on his Mac into a file, if that is little work (there may be one for stalls already: `stalls.txt`).

**First sign of life:** the table of point 1.
