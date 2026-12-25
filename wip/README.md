# Point 25, part 2: paused

This folder goes away before the pull request. This branch has the rules and the screens for 2 to 8 teams, with main up to #92 and #93.

**Tested on this state:** it builds, and the 28 comparison matches of two are the same as on main. NOT run: all rule tests, the self-test, the graphics budget (`tools/test_all.sh`).

**Saved as patches**
- `speed.patch.gz` (on c76261a5a39b0b975c96bf284713849f9fe1b60e): fast path search and sight on maps of 2 km. Its last commits are not reviewed, and nobody has reported on them.
- `ai.patch.gz` (on d7da0e63794772961fa835b3b918f5846aa6e0de): draft of the computer that knows several enemies, for part 3. Not tested, has debug prints.

**Next steps**
1. Merge the speed work: no lost ways, no tick over 50 ms (about 105 to 109 ms at worst without it), no environment variables left.
2. `SpeedTest -- check` crashes on maps with more than two starts (Map.RetreatTime from MapCheck).
3. `tools/test_all.sh`, a review, pictures in design/shots, remove wip/, pull request. Then part 3.

**Known gaps of the screens:** never seen running: the loading screen for teams, "You are out" with a living ally, many countdowns. A player who is out while an ally fights on and then leaves is not saved in the record. No news when other teams take vents from each other.
