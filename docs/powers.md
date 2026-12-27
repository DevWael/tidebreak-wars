# Powers of the commander

A player earns points in battle and spends them on powers. Twice in a match he chooses one more. On the screen they are "powers"; in the code each one is a `Boon`, because a `Power` there is a big weapon.

## For players

- **Points** come from what you destroy: 200 money of the enemy is one point, a building counts half. You also get a third for what you lose yourself, so who is behind has them too. Nothing for your own units.
- **The first choice** opens at 10 points, **the second** at 100. That is at about minute 6 and minute 10. To choose costs nothing, each use costs points.
- The bar stands beside the build menu. One click takes a power. To use one: click its picture, then the place. A right-click or Esc puts it away. Hold the tide needs no place.

| Power | Choice | Points | Does | Against it |
| --- | --- | --- | --- | --- |
| Smoke | 1 | 15 | 28 m, 25 s. Nobody on the ground sees in or through; who stands in it sees 12 m | Aircraft and an air photo see into it |
| Repair drop | 1 | 25 | 26 m, 10 s. Your side gets back 60% of its health, buildings 30% | It stays in one place, and it does not save who is shot at once |
| Air photo | 1 | 15 | 60 m, 15 s. Shows everything, hidden units too, but not a submarine that runs silent. Units there take +25% damage | Leave the circle |
| Hold the tide | 2 | 40 | The sea stands still for 30 s, for everybody. Then nobody can hold it for 90 s | It is short, and it helps the enemy as well |
| Paratroops | 2 | 45 | After 4 s two squads with rifles and two with rockets land on dry ground that you know | Turrets, tanks |
| Full speed | 2 | 30 | 28 m. Your units there drive +40% and load twice as fast for 15 s | Step back until it is over |
| Power cut | 2 | 35 | 26 m. Enemy buildings stop for 12 s, turrets too | Units beside the turrets |

In the first choice all three are offered. In the second one, Hold the tide is always there, with two of the other three, drawn by the seed: the same for everybody. **With a sea that stands still** the other three stand there.

## Decisions

- **Matches with bases have powers, and survival has them for the players.** Waves have none: they have no commander. **A race for vents has none**: it is short, both sides get equal free units, and points would only make the leader stronger.
- The set-up has a switch, On at first. The rules themselves take Off when nobody says anything (`MatchSetup.Boons`), so old tests, measurements and fingerprints stay as they were.
- No keys, no voice, no text when one is used. A choice that is open glows in gold, and that is all.
- No power hits a building or a unit by itself. That is what the big weapons do.
- Units aboard a transport are out of reach of every power, and a photo does not show them.

## How it works

- `Boon.cs` is the one table with all numbers. `Match.Boons.cs` counts points, opens choices, takes the two orders (`ChooseBoon`, `UseBoon`) and starts each power. `World.Boons.cs` is what they do to units. `Rush` and `Dark` are conditions in `effects.csv`.
- **The sea:** `SeaClock.Hold` puts a pause into the clock of the match. Everything asks that clock, so forecasts, ways, warnings and the computers know at once when the sea will come. `HeldUntil(tick)` is how long it has been held in all, `HoldLeft(tick)` how long it still is.
- **Before a power works** (its `Delay`) everybody who sees the place sees the circle.
- **The computers** (`BoonMind`) choose by dice and use only what their side has seen. Smoke goes between their army and the turrets in front of it, repair to where most is broken, a photo to where a fight goes on or into smoke of the enemy. They hold the sea when it would take their tanks or leave their ships behind, and not when it would save more of the enemy. The levels differ in how often they look, how long they wait between two uses and how small a reason is enough.
- **The screen:** `BoonBar` (the bar), `Battle.Boons` (the mouse), `BoonView` (plane, smoke, light on the ground), `BoonArt` (pictures and words). The held sea is in `water.gdshader`: the waves stand still, and light runs out from where you look.
- For pictures: `tools/stage.sh ... --powers "--uses=Smoke,0,165,345,1;..."` uses powers at a second of the match.

## Measured

`dotnet run -c Release --project src/SpeedTest -- boons 1v1 6 Medium minutes=30 same=france only=Repair`: computers with one power against computers without any, each match twice with the sides changed.

**Who wins is a poor measure here.** With the countries that the seed draws, the winner of all 20 matches was the same with and without powers, so each power came out as exactly 10 : 10. That says that no power turns a match that is uneven, and nothing about how strong it is. So both sides get the same country (`same=`), and what counts is by how many points the side with powers is ahead at the end.

| Only this power | Ahead, in points | Uses in a match | Wins : losses : open |
| --- | --- | --- | --- |
| Smoke | +4 ± 11 | 1.3 | 16 : 13 : 19 |
| Repair drop at 20 points | +38 ± 11 | 12.8 | 21 : 11 : 16 |
| **Repair drop at 25 points**, 60 s of rest | +23 ± 8 | 9.3 | 21 : 15 : 12 |
| Air photo | -5 ± 12 | 10.1 | 13 : 11 : 24 |
| Hold the tide | +1 ± 8 | 1.3 | 14 : 16 : 18 |
| Paratroops | -4 ± 12 | 5.9 | 21 : 13 : 14 |
| Full speed, loading 35% faster | -20 ± 11 | 3.0 | 12 : 17 : 19 |
| **Full speed**, loading twice as fast | +14 ± 11 | 4.9 | 18 : 12 : 18 |
| Power cut | -2 ± 9 | 1.6 | 15 : 14 : 19 |
| All of them | +17 ± 9 | | 21 : 16 : 11 |

24 pairs for each line, with France, Russia, China and the United States, Medium, Storm Coast, on December 27, 2026. A match brings a player about 490 points, so 20 points are 4%. "±" is one standard error. The two bold lines are measured with other seeds than those that led to the change (`from=100`).

**What that says, and what it does not.** Repair drop is the strongest in the hands of a computer. For all others the difference is too small to be told from chance: no power is much too strong, and which of them is a little better is not known. How strong they are for a person was not measured: a person will hold the sea and lay smoke at better moments. After these measurements aircraft and photos learned to see into smoke; the table was not made again for that.

**Time.** Eight computers with bases on Great Delta, 14 minutes, twice each: 0.96 and 0.99 ms a tick without powers, 1.08 and 1.10 with them in one match; 0.70 and 0.70, 0.74 and 0.79 in the other. No tick over 25 ms was one in which a power was used or began.

**Unions and countries** (rule 6 of [threads.md](threads.md); `powers` at the end of the command switches them on). Matches without powers have the same fingerprints as before.

| `bases 200 Medium Medium change soviet=1`, the Soviet Union wins | without | with powers |
| --- | --- | --- |
| The first 200 | 107 | 118 |
| `from=1000`, `1200`, `1400` | 121, 112, 126 | 124, 119, 134 |
| All 800 | 58% | 62% |

- **The Soviet Union is above the 45 to 55% of rule 6 without any powers.** The first 200 matches alone do not show it. Powers may add a little: 3.6% with an error of 2.4%, which is not proven.
- `countries 200 Medium plain powers`: USA 51, France 52, Germany 44, Pakistan 58, Ukraine 47, Russia 55, China 52, Egypt 58, North Korea 46, Iran 56%, each ± 4. Germany and North Korea are just below 47%. Without powers they have 46 and 47% in the same matches, so powers are not the reason as far as can be told.
- The tool keeps all matches in memory: more than about 400 at once end with "out of memory". Use `from=`.

**Not measured:** other levels against each other, other seas and maps, and survival. The tests play powers at all four levels, and the clock at all speeds of the sea.

![A choice is open](../design/shots/POINT-15-choose.jpg) ![Repair drop, smoke and a power cut](../design/shots/POINT-15-fight.jpg) ![The sea is held](../design/shots/POINT-15-held.jpg)
