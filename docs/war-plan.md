# A plan that friends make together

Hold the key under Esc and draw on the ground or on the small map. Everybody on your side sees the line grow while your hand moves, and the computers beside you do what it says.

| You draw | It means | What allied computers do |
| --- | --- | --- |
| A line | Go there | Send what fits, along the line, at the time the arrow says |
| A closed line | Hold this | Stand in it, spread along it, and come back to it after a fight |
| A cross, in two strokes or one | Not here | Choose no goal of their own there |

The right button takes back what is under the mouse, or else your last one. Nobody takes back what another has drawn.

![An arrow over a flat waits for the sea](../design/shots/plan-arrow.jpg)
![The sea has gone](../design/shots/plan-moment.jpg)
![Two allies hold what is ringed](../design/shots/plan-ring.jpg)
![The two lightest colours on snow](../design/shots/plan-snow.jpg)
![While the world is built](../design/shots/plan-loading.jpg)

## Decisions

- **One key, and the shape says the rest.** There is no menu and no mode. `Draw` is the key under Esc. A tap of it still means *look here*; the wheel with the four signs of [an evening with friends](evening.md) has moved to Shift and the same key. A button above the pictures of the allies and a place on the first wheel of the controller give the chalk for one drawing without the key.
- **The shape is read by the rules of a table, not of a drawing program** (`src/Rules/Chalk.cs`): the hand trembles, a ring does not have to close, a cross can be one stroke. A line shorter than 24 m says nothing. After a line the hand has 0.75 s for a second stroke that makes a cross of it, with the controller 1.6 s. Two strokes that are no cross are two drawings.
- **The moment.** When the sea has gone, a light runs along the arrow for three seconds and foam draws back to both sides of it. Without a sound.
- **Many plans.** The three newest are quite clear, older ones fade behind them, but one that waits for the sea stays easy to see.
- **At low water.** An arrow whose line crosses a flat that is under water, or soon will be, waits by itself: it is hollow, shows the sign of the tide and the time, and fills as the sea leaves. Nobody has to set a time. Whoever follows it stands at the foot of it before that.
- **What is drawn is an order of the match** (`OrderKind.Draw`), so replays, saves and all computers of a match together have it. A match in which nobody draws is the same as before, to the last number.
- **The line under the hand is no order.** It goes to the friends as small notes, thirty in a second at most (`src/Together/Strokes.cs`), and the referee sends them only to the same side. The other side gets nothing and shows nothing.
- **It goes away by itself.** An arrow three minutes after its time, or soon after somebody is there. Rings and crosses after eight minutes. Nobody has more than eight; the ninth takes the place of the first.
- **The own base comes first.** A computer in alarm follows no plan. It keeps something back for each drawing that nobody follows yet, so several drawings share the army. What it cannot reach, or does not dare to, keeps it from no other drawing. Only drawings of persons count: computers do not draw.
- **A cross forbids a goal, not a way.** Units may still drive through it. To forbid the way would need other routes for a whole side, and whoever draws a cross means "do not attack there". What comes within 75 m of an own building is fought all the same.
- **Who comes** stands on the drawing as the small round sign of the ally that [asking for help](teams.md#marks-of-allies) has too: chevrons on the way, a flag when there. No words, no message. The only sound is chalk.
- **Dark powder lies beside every stroke,** so that yellow and mint are seen on bright snow too.
- **Below everything.** The chalk lies on ground and water and under every unit, building and sign.
- **Before the match** one draws on the picture of the coast: on the set-up page with computer allies, at the table, and while the world is built. There the pointer is a piece of chalk. Everybody gives his own drawings as orders when the match begins. On another coast they are gone, and when somebody changes sides at the table everybody shows his own again, only to those who are beside him now.
- **The next wave, and the walking island,** are thin hollow lines in the colour of the enemy, on the way that these units would take. That of a wave fills until it comes, that of the island as far as it has walked. The game only shows what the card with the next wave says anyway.
- **The story of the match** shows each drawing at its time, for 1.6 seconds at least, and only those of your side.

- **A line of more than 12 km says nothing,** and of what one player draws in one tick only the last eight count: so nobody can slow the others down with it.

## Measured

On four processors without a graphics card, eight players in two teams of four, five minutes, with a drawing every ten seconds and without: the plans themselves cost 0.03 ms a tick at most. The worst half minute took 4.7 to 5.3 ms a tick with them and 3.3 to 3.7 ms without, but not because of the plans: units that follow one cause 4 % of all cells that the search for ways looks at. The match goes another way, and in this one a ship looks for its way 41 times anew, because its long second search begins again whenever somebody builds (`World.LookAgain`). That happens without plans too, less often in these matches. The slowest single tick was the same, about 90 to 100 ms. When nobody draws a match has the same fingerprint as before (two matches of five minutes, compared with the state before). The longest line under a hand, 900 places across the whole coast, is made anew in less than 6 ms.

## Where it is

| What | File |
| --- | --- |
| The shape of a drawing | `src/Rules/Chalk.cs` |
| The plans of a match, their time and tide | `src/Rules/Match.Plans.cs` |
| What a computer does about them | `src/Rules/Builder.Plans.cs` |
| The hand, and what lies on the ground | `game/Battle.Plans.cs`, `game/ChalkLines.cs`, `game/chalk.gdshader` |
| Mouse and controller, time and signs on it, small map | `game/PlanPen.cs` |
| Before the match | `game/ChalkBoard.cs` |
| Waves and the island | `game/Battle.Threats.cs` |
| The story | `src/Film/Chart.cs`, `game/StoryMap.cs` |
| Its sounds | `tools/sounds/chalk.py` |

Tests: `PlanTests`, `--only=plans`, `--only=planstogether`, and the plan with a controller in `--only=pad`. Pictures: `PARTS="plan plan-night plan-loading,plan-setup plan-story plan-wave plan-isle plan-snow,plan-sand" tools/screens.sh FOLDER 1280x720`.

