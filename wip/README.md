# Point 25, paused: where to go on

The branch itself is the first pull request, without the game's screens: the rules take maps of any size, 509 rule tests pass, and the
28 old matches have the same fingerprints. The game project does not compile until 2-game.patch is in. Delete this folder before a pull request.

| Patch | What | Applies to | State |
| --- | --- | --- | --- |
| 1-teams | Rules for 2 to 8 teams, tests, match tool, docs | this branch | Finished; tests passed before the last merge |
| 2-game | Screens on maps of any size | f1586ba | Built and started; pictures of the large map, self-test and budget not done |
| 3-speed | Paths and sight on large maps | f1586ba | In the middle, not reviewed or tested |
| 4-computer | The computer that knows several enemies | this branch at d7da0e6 plus an earlier 1-teams (d7da0e6) | In the middle, not reviewed or tested |

Next: 2-game, review, tools/test_all.sh, pull request 1. Then 1-teams and 3-speed with team colours, signs and result screens, pull request 2.
Then 4-computer, pull request 3. Known: single ticks up to 466 ms on the large map, a race for vents needs long to start, matches of
eight last over 60 minutes. tools/ has the helpers (paths in them need changing); inventory.md lists every place that counts on two sides.
