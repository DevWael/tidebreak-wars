# Fair seas: where the work stands

Working notes of the branch `fair-seas`, December 25, 2026. Nothing is repaired yet.

**The edge comes from the land and not from the code.** The halves of the real maps were drawn separately. With the halves exchanged (`turned`) the edge changes sides. Races for vents, Hard against Hard, first side : second side:

| Map | Sea | As it is | Halves exchanged |
| --- | --- | --- | --- |
| Nile Delta | High water | 47 : 3 | 1 : 29 |
| Strait of Malacca | High water | 37 : 13 | 5 : 25 |
| Bay of the Mount | Low water | 39 : 11 | 13 : 17 |
| White Sea | Slow | 2 : 14 | 24 : 16 |

The Bay and the White Sea need more matches. `mirror` shows that both versions of a match with the slow sea are the same for 12 to 47 seconds. On the Nile Delta and the Bay, where left and right are exchanged, they part after one second: not explained yet.

**Which part of the land it is, is open.**

- The ways to the vents take both sides nearly equally long, also for hovercraft, which `Places.Difference` does not measure.
- The start places of the Nile Delta are 24 m (land) and about 18 m (sea) away from mirror images. On the Bay it is about 17 m and 14 m, on the White Sea and Malacca one cell.
- Broken off: the Nile Delta at high water with both halves and starts made identical stood at 5 : 8 after 13 matches, too few to say anything.

**Go on here:** play the Nile Delta at high water, 24 matches or more each, with (1) identical land and starts, (2) only identical starts, (3) only identical land, (4) the map known, (5) nothing that blocks the view. What makes the edge go away is the cause. These switches were only in a scratch copy and have to be written again. Then repair, measure Slow first, then unions and countries.

    dotnet run -c Release --project src/SpeedTest -- fair 400 maps=Nile seas=HighWater kinds=Vents levels=Hard file=fair.csv
    dotnet run -c Release --project src/SpeedTest -- mirror 6 Medium map="Nile Delta" sea=Slow

Not run yet on this branch: the rule tests and `tools/test_all.sh`.
