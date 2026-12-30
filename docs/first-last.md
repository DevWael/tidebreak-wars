# The first and the last minute

How a match begins and how it ends. Both are for the eye only: rules, fingerprints, saves and replays are the same with and without them. One switch turns both off: Settings, View, **Start and end scenes**. Any key, a click or a button of the controller ends them at once.

## The start, under 10 seconds

1. **In over the sea.** Low, past what this coast is known for (a fort, a lighthouse, a village), in the light and the weather of this match. So one has seen where the sea is before the first order.
2. **The face of each enemy** comes in from the side, once, with his flag and his name in his colour. No card and no word.
3. **The landing.** The command vehicle comes with its first vehicles, unfolds, the flag goes up. Ten soldiers jump off, stand in line, salute and go inside.
4. **The camera is low and near while the base unfolds,** and then goes in one movement to exactly the usual view. The panels come, and the match has its first tick.

- **Nobody loses a second:** the match waits at tick 0. The computers wait too.
- **The second match on the same coast on the same day is shorter** (5 seconds), and so is every mission, which has its own beginning.
- **A match that is loaded has no start.**
- **The soldiers and the vehicle of the start are no units.** Nobody can choose or lose them. The first vehicles are the real ones, drawn on their way to where they stand.
- **The fog of war is lifted for the flight,** or the sea would be grey. Vents, places and enemies are still shown only as far as the player knows them.

## The end

1. **The last blow, 5 seconds.** The last building falls while the time nearly stands still. The camera stands where a film would put it (`FilmDirector.Falls`), and those who did it are in the picture.
2. **The flag, 7 seconds.**
   - *Won:* the own flag goes up over the place, on dry ground beside the ruin. The camera stands among the soldiers who raise it: they salute, turn round and raise their arms, with the army behind them. Meanwhile guns fire three volleys, ships sound their horns, birds go up, and the light goes over to that of the evening.
   - *A team has won:* the flags of up to two allies go up beside it, whole and not over the ruin.
   - *Lost:* quiet. The flag of the winner, rain or snow, smoke, and the tide takes the flats. No shouting.
3. **The table** comes over the same field, which stays behind it with its real wrecks and burnt woods and turns slowly.

Where no building falls (vents, the harbour, a mission) the first part is left out. The flag goes up where most of the winner's army is.

Two kinds of match have an end of their own when they are won (`game/Battle.Endings.cs`), and so does a region of the coast:

- **King of the harbour.** The flag is on the quay. Up to eight ships sail slowly in a ring around it and sound their horns one after the other, and the camera lies low over the water inside the ring, so they pass behind the flag and never before it. Only ships that float at that moment: one that lies on the flats stays there. Where the water is no whole ring they sail in line along as much of it as there is. When no ship floats, the vehicles near the quay sound their own horns.
- **Survival.** The flag is beside the own base, with the soldiers. It was a long night, whatever the hour of the match was, and now it gets light. What is left of the last wave turns round and leaves.
- **The war for the coast.** When the player takes a region his flag goes up on the map, and a ship before that coast greets it with one horn.

Missions have the same end as other matches, with their own word below and their own way on.

When one of several teams is out, its last building falls in its own way and its flag comes down with it. Only who looks there sees it. All others have the message as before.

## The table

- **One column of one width:** each fact once: how it stands in large numbers with one flag for each side, what is new (the medal as the one large thing, the record in one line below it), the match as one line quiet and as wide as the panel, with its time and numbers at the ends, one quiet line with the face and the last word of the enemy commander and the score between him and the player, and all keys in the steel foot. Below the word VICTORY stands a line only where the numbers do not say how it was decided (missions, waves, the island, a harbour won by bases). The key that brings on is golden and stands at the end. "Send feedback" is a quiet link below the row.
- **A plain line for each side** over the whole match, in its colour: how strong it was, or its points. They fill the whole width.
- **What comes next:** after a victory the next level is the golden key and PLAY AGAIN a quiet one. After a defeat PLAY AGAIN is golden, and one level less a quiet key in the foot.
- **At most four signs**: where it turned (golden), up to two that decided much, and the end. A click shows that moment again, five seconds before it, as a replay. Back from there is the table.
- **The living map:** the whole match runs by once on its coast. A press opens its page, with the unit of the match and the film: [story.md](story.md).
- **One number for each side:** what it lost, its points, its time in the harbour or its waves. More than two teams have their list.

What turned a match (`src/Film/Story.cs`): the first shots, the largest battles, a big weapon, a giant that falls, a command post that is lost, a team that is out. A battle counts by what one side lost more than the other. Whole numbers and no chance: the same match always has the same story.

## Who does what

| File | What it does |
| --- | --- |
| `game/Overture.cs`, `Skyline.cs` | Plans the way in: tries some hundred ways and takes the best. Knows how high everything is |
| `game/Battle.Overture.cs`, `OverturePage.cs` | Flies it, and what lies over it |
| `game/Battle.Finale.cs`, `FinalePage.cs`, `FilmDirector.Last.cs` | The last minute, the word over it, and its places for the camera |
| `game/Battle.Endings.cs` | The ends of the harbour and of survival |
| `game/Terrain.Curtain.cs` | The light of both |
| `game/Main.Curtain.cs` | When they are shown, and the ways to a moment and back |
| `game/ResultScreen.Story.cs`, `src/Film/Story.cs` | The table and what it tells |
| `game/Curtain.cs`, `tools/curtain.sh` | Pictures for builders |

Tests: `tests/Rules.Tests/StoryTests.cs` and the part `scenes` of the self-test.

## Decisions

- **No match begins later because of its start.** To find the way takes less than 0.1 s, beside the drawing and beside the first pictures. Only the villages take about a second, so the menu works them out for the map that is chosen, after the land (`Ahead`). Who presses START before that waits for nothing: the way then passes a fort or only the sea.
- **The ships of the harbour are put into their ring by the cut.** The match ends with them somewhere near, and to sail there would take a minute. Nobody sees them jump, and no rule knows of it.
- **Haze and what shines on the water.** Godot mixes its haze into a drawing with `blend_premul_alpha` even where that is clear, so foam on the water had a pale square around it, here and in the film. Such a shader needs `fog_disabled`. Without haze, as in the usual view, nothing was seen of it.
- **Slow motion is no rule.** After the last tick nothing is reckoned any more: vehicles roll out, jets fly a circle, and the pieces fall on the clock of the pictures.
- **A key in the first second of the end does nothing.** It was meant for the battle.
- **A flag comes down whole, and before its building falls:** when a quarter of its health is left. A building that goes at a single blow has no flag any more. When a nuclear weapon has decided the match nobody cheers and no gun fires. Both are the rules of docs/countries.md, Respect.
- **In Arabic and Persian the line runs from right to left,** as that of a replay.
- **The word stands in the scene where it stands over the table,** so nothing jumps.
- **After a film or a moment the field is a still picture.** Its battle is gone by then.
- **Matches together over the network** do not wait for a start. The short one is flown while others still load, and is cut in the moment in which all are there. When they are there within half a second, there is none. Under the face of a friend stands his own name. The end is seen by everybody, each with his own flag; when somebody wants one more match meanwhile, the table comes after the scene.

## Open

- **Not heard and not seen on a real screen.** Nobody has listened to the horns of ships and vehicles yet, and nothing here has run on a real graphics card.
- **Seen only with help, or not at all.** The ring of ships was looked at in a match to which ships were added and whose harbour was set as won. A nuclear end was seen only as a defeat. What is left of a last wave is checked by the self-test, but no picture shows it leaving.
- **The end of a team shows at most three flags.** With four allies of four countries one is left out.
- **Pressing START at once** may pass by the villages, as said above. With the same number a match then has another way in than after a wait in the menu. Nothing but the picture depends on it.
