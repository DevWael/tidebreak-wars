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

TABLE
