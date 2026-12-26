# Point 25, part 2: paused

This folder goes away before the pull request. This branch has the rules and the screens for 2 to 8 teams, with main up to #92 and #93.

**Tested on this state:** it builds, and the 28 comparison matches of two are the same as on main. NOT run: all rule tests, the self-test, the graphics budget (`tools/test_all.sh`).

**Saved as patches**
- `ai.patch.gz` (on d7da0e63794772961fa835b3b918f5846aa6e0de): draft of the computer that knows several enemies, for part 3. Not tested, has debug prints.

**Next steps**
1. (done) speed work merged
2. (done) map check for many starts
3. `tools/test_all.sh`, a review, pictures in design/shots, remove wip/, pull request. Then part 3.

**Known gaps of the screens:** never seen running: the loading screen for teams, "You are out" with a living ally, many countdowns. A player who is out while an ally fights on and then leaves is not saved in the record. No news when other teams take vents from each other.
