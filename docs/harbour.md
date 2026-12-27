# King of the harbour

A match with bases about one place: the first team that has held the harbour for ten minutes in all wins. For 2 to 8 teams on all big maps. This page says how it works, why it was decided so, and what was measured.

## For players

- **To play it:** PLAY, Change rules, King of the harbour.
- **The harbour** is a pier with a lamp in a ring of buoys. You see it from the start, also under the clouds. On the small map it is the round plate with the anchor.
- **To take it,** have somebody with a weapon in the ring for 6 seconds, and no enemy. It stays yours when you leave.
- **Your clock runs** as long as it is yours and no enemy stands in the ring. The strip at the top has the clock of each team. The one that runs is lit. A click on it shows the harbour.
- **It moves once.** When the first team has 4 minutes, the harbour says where it goes, and two minutes later it is there. Clocks stay as they are.
- **The sea decides who comes.** Tanks drive there at Ebb, ships sail there at Flood.
- Whoever destroys all others wins too.

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| Must somebody stay there? | No. It stays yours until somebody else takes it | The sea drives tanks out at Flood and strands ships at Ebb. A clock that stops with every tide would be a match without end. It is also how vents work, so there is nothing to learn |
| Who counts? | Everything with a weapon that stands or swims there. No aircraft, no buildings, nobody up to the neck in the sea, no submarine under water | Aircraft over the ring would be too easy, and what you cannot see cannot be driven out |
| Can one build there? | No, not in the ring | A turret would end the fight |
| When does it move? | At 4 minutes of the first team, with 2 minutes of warning | Nobody can win before it has moved, so every match has both harbours. Whoever is behind gets a second chance, and whoever leads can prepare |
| Which one is next? | The other pier. Both stand there from the start, only one has a light | Nothing appears out of nowhere |
| What does everybody know? | Where both harbours lie, all clocks, who holds it and that somebody fights for it. Not with what: units show only to those who see them | The strip is the score of this match, and a score is public |
| Allies | One clock for the team | They win together |
| News | One line, when it moves. Everything else is seen: the ring, the strip, the plate | Few messages |
| Is it a match "with bases" for medals? | No, a kind of its own in the record | A win here does not need a fallen base |

## Where the harbours lie

`src/Rules/HarbourPlan.cs` finds them by the ground alone, so a new map needs nothing. It looks for low ground (or ice) which tanks reach at Ebb and ships at Flood, away from bases, vents, gold and places to capture. Of all pairs it takes one that is about as far for every player of this match, by land and by sea, and what the first one takes from somebody the second one gives back. The seed picks one of the best six.

`dotnet run -c Release --project src/SpeedTest -- harbours 8 story players=4 map="Salt Coast"` lists them, with the way of every start.

## What the computer does

`src/Rules/Builder.Harbour.cs`. Each level sends a share of its army, more of it when another team is ahead. Once the harbour is its own and quiet, a guard stays and the others go back to the war. When it moves, they go there in time. A base that is attacked comes first: those at the harbour go home. It builds more ships than in other matches, because the harbour is also taken from the sea.

## What was measured

@@MEASURED@@

## For builders

| Code | What it does |
| --- | --- |
| `src/Rules/Match.Harbour.cs` | The rules. `Match.Harbour` is null in every other match, and then nothing of the fingerprint changes |
| `src/Rules/HarbourPlan.cs` | Where they lie |
| `src/Rules/Builder.Harbour.cs` | The computer |
| `game/Battle.Harbour.cs`, `HarbourMark.cs` | The ring, the buoys and the pier |
| `game/HarbourPanel.cs`, `Minimap.Harbour.cs` | The strip and the plate |
| `src/SpeedTest/HarbourCheck.cs` | The word `harbour` in `teams` plays matches of this kind |

The part `harbour` of the self-test and `HarbourTests.cs` hold it all.
