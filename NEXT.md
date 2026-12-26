# Where survival stands (take this file out before the pull request)

Paused on December 26, 2026, because the new arsenal goes first.

## Done and pushed

- The rules, the screens, the record, saving, the narrator list, the measuring tool, the tests and docs/survival.md. What is decided, and why, stands in docs/survival.md.
- A fresh reader went through it. All eleven points but the table in the docs (below) are changed in the code: medals and best wave stay after the goal, a smaller wave when the friend falls, landings begin on the water and in boats (Ukraine too), no empty wave, the preview follows early (every 10 s, not in the last 25 s), "Stop as the winner" works in a match that stands still, own hints, and the set-up of before comes back.

## Tests so far

- Rules: all of SurvivalTests pass with the newest code. The whole suite has NOT run to its end.
- Self-test, part `survival`: before the last changes one check failed (the pause menu: `Inside()` does not like a label of one digit, so it asks only `Fits()` now). It has NOT run since then.
- `tools/test_all.sh`, the fingerprint of other matches and the budget: NOT run yet.

## Measured (sea Slow, one match each, a computer of the same level in the place of the player)

These are from before the changes of the fresh reader.

| Waves survived | Storm Coast | Salt Coast | Great Delta | Northern Fjords |
| --- | --- | --- | --- | --- |
| Easy | 6 | 7 | 6 | 7 |
| Medium (1,150) | 17 | 21 | 19 | 17 |
| Hard | 18 | 21 | 18 | 21 |
| Admiral | 16 | 18 | 15 | 19 |

- Storm Coast, a Medium player: 26 of the Easy waves, 10 of Hard, 4 of Admiral (Easy waves, Hard and Admiral have not changed since). Salt Coast, a Hard player against Admiral: 7. Storm Coast, Hard with a Medium friend: 16.
- Unlimited money with the factor that grows: Medium 14 (Storm Coast), Hard 15 (Great Delta). Admiral on Salt Coast and Storm Coast did not finish. With the old fixed factor of 1.7 a computer on Admiral held all 30 waves on Salt Coast, 2.87 ms a tick on average, 99% below 10.1 ms.
- Every wave had contact with the base in every match. A tick takes 0.1 to 1.4 ms on average with earned money. The worst, 47 to 170 ms, is mostly when a wave is planned.

## Next

1. Merge the newest main. With the new arsenal: give new roles a line in `_byLand`, `_bySea` and `_byAir` (Match.Survival.cs), then measure again, because the numbers above will change.
2. Measure Admiral with unlimited money: `waves 1 Admiral Admiral rich sea=Slow most=30 map="Salt Coast"`. It takes several minutes. It should fall before wave 30.
3. Put the results in docs/survival.md in place of `@@TABLE@@`.
4. Self-test: `PARTS=survival tools/selftest.sh 1600x900 --shots=FOLDER`, and look at the pictures.
5. Pictures of a real wave: `LIMIT=1800 tools/look.sh FOLDER match 1600x900 --survival --map="Storm Coast" --wave=9` (new in Pictures.cs, never seen to its end: after more than ten minutes there was only menu.png. A lower wave is quicker). Two or three go to design/shots/survival-*.jpg.
6. `tools/test_all.sh` until ALL PASS, take out this file, open the pull request, report to the coordinating session.
