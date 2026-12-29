# King of the harbour

A match with bases about one place: the first team that has held the harbour for ten minutes in all wins. For 2 to 8 teams on all big maps. This page says how it works, why it was decided so, and what was measured.

## For players

- **To play it:** PLAY, King of the harbour.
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

A coast that a player has drawn can have no flats, no sea or no land. There a harbour lies wherever everybody gets to, by land or by sea, on low ground if there is some, and at last wherever there is room. Before, more than half of such coasts could not begin this match.

`dotnet run -c Release --project src/SpeedTest -- harbours 8 story players=4 map="Salt Coast"` lists them, with the way of every start.

## What the computer does

`src/Rules/Builder.Harbour.cs`. Each level sends a share of its army, more of it when another team is ahead. Once the harbour is its own and quiet, a guard stays and the others go back to the war. When it moves, they go there in time. A base that is attacked comes first: those at the harbour go home. It builds more ships than in other matches, because the harbour is also taken from the sea.

## What was measured

December 27, 2026, computers on Hard, slow sea, with places to capture.

| Match | Length on average | How it ended |
| --- | --- | --- |
| One against one, Storm Coast (12) | 20 min | 5 at the harbour, 7 by the fall of the base |
| Four teams, each map (40 each) | 27 to 28 min | 125 of 160 at the harbour, 35 by the fall of the bases |
| Eight teams, Salt Coast and Great Delta (24 each) | 35 and 29 min | All finished within 70 minutes |

**Wins of each start place, four teams, 40 matches on each map.** On the maps for eight each start was there 19 to 21 times, so about 5 wins are fair. On Storm Coast each was there 40 times, and 10 are fair.

| Map | Start 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Storm Coast | 12 | 16 | 8 | 4 | | | | |
| The same matches without the harbour | 20 | 12 | 5 | 3 | | | | |
| Salt Coast | 4 | 0 | 8 | 6 | 7 | 5 | 2 | 8 |
| Without the harbour | 2 | 0 | 6 | 8 | 6 | 2 | 6 | 7 |
| Great Delta | 7 | 3 | 7 | 5 | 0 | 7 | 7 | 4 |
| Without the harbour | 11 | 6 | 7 | 3 | 0 | 7 | 3 | 2 |
| Northern Fjords | 9 | 0 | 6 | 12 | 4 | 3 | 2 | 4 |
| Without the harbour | 8 | 0 | 7 | 15 | 3 | 2 | 0 | 2 |

Storm Coast is the old one with four start places.

**Eight teams, 24 matches, 3 wins are fair:** Salt Coast 5, 2, 4, 1, 6, 0, 5, 1. Great Delta 2, 1, 1, 2, 3, 5, 6, 4. Northern Fjords 1, 0, 4, 4, 3, 5, 5, 2, 31 minutes on average.

**The starts are not all equal, and the harbour is not the reason.** Start 2 of Salt Coast, start 5 of Great Delta and start 2 of Northern Fjords won none of about 20 matches, with the harbour and without it. The reason was the land. It was changed on December 28, 2026, after these matches: [maps.md](maps.md#fair-starts-in-matches-of-four). The harbour is not measured again yet.

**The time of a tick** with eight computers on Salt Coast, 30 minutes, three matches each, one at a time: 1.33, 1.42 and 1.72 ms on average with the harbour, 1.58, 1.36 and 1.60 ms without. The harbour costs nothing that can be seen.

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
