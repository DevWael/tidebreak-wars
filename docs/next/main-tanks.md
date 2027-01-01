# The main tank comes back

For version 0.35. Read [rules.md](rules.md) first, then [../jobs.md](../jobs.md), [../countries.md](../countries.md) and [../rules.md](../rules.md).

**What was counted** on January 1, 2027, Hard, one against one, 60 matches each (`armies 1v1 60 Hard from=720000`): computers build the **Bulwark**, the main tank of the Soviet Union, in 0 to 2 % of the matches, and it was 11 to 12 % in an earlier count. The Halberd of NATO comes in 21 to 27 %, about four each. Mules, Thunderheads, Skiff Lancers, Hammerheads, Chameleons and Striders make the armies. Also hardly ever: Colossus 0 to 7 %, Mole, Turtle, Furnace, Coil Crawler, Falconer, Clay Guard (0 %).

A player of Red Alert 3 expects tanks to roll when the enemy comes. An army of light vehicles and guns on wheels does not look like one.

1. **Find out why,** with numbers: what `Builder.Worth` says of each land unit in a usual match, minute by minute, and what wins over the Bulwark. Is it the price, the speed, the late Tech Works, or does the sum forget something (armour in front takes the fire for those behind it; it crushes; its ability)?
2. **A front.** Armies need somebody in front. A rule of thumb, no quota: who has many soft ones that shoot from far wants somebody hard before them, and the one in front is then worth what he keeps alive. The player should see the formation: tanks first, artillery behind (`World.March.cs`, `PlaceOfRank` are there already).
3. **Main tanks in the hand of a player** must be worth it too: a duel, ten against ten, and with artillery behind them, for the same money, against what he would build instead. If it is the strength or the price, change the numbers in `units.csv` and say what it does to the countries.
4. Then the others that nobody builds, each in one line: give it a job, a price, or leave it with a reason.

**Goal:** the main tank of its side in at least 60 % of the matches that reach minute 12, several of them, on large coasts and small ones, on Medium, Hard and Admiral. As strong as before: new against old 47 to 53 % of at least 240 matches. No country moves by more than chance; NATO against the Soviet Union stays between 42 and 58 % on each coast. No army of one kind: evenly used types as many as before.

**First sign of life:** the table of point 1 and the reason, in `docs/main-tanks.md`.
