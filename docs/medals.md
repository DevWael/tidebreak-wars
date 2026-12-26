# Medals

There are 24 medals in four ranks: bronze, silver, gold and pearl. They stand on the page YOUR RECORD, each with its condition and how far you are. A new one shows on the result of the match that brought it.

## The rules for all of them

- Only finished matches count, as for [your record](record.md). Medals are counted from the saved matches again each time. No total is saved, so deleting the record deletes the medals too.
- Silver medals ask for Medium or better, gold and pearl ones for Hard or an Admiral. Only Ten Flags is gold and asks for Medium. With several enemies the level of the best one counts, and your side may not have more players than all enemies together.
- A medal about the tide needs a sea that moves. It can be won on Slow, the usual one, as well as on Normal, but not on one that stands still. Times in a medal are the same for every sea.
- "Lost to the sea" is what the record counts so: drowned, sunk in quicksand, or fallen with a bridge.
- With a partner, vents, destroyed enemies and losses to the sea are those of the whole team. Wrecks, ranks, taken and lost buildings are your own.
- What was won stays won. Later defeats take nothing away.
- Matches from before the medals count as far as their saved facts go. They do not know some things, such as wrecks or lost buildings, so they cannot win a medal that asks for these.
- Settings, Gameplay, "Your record": with "On, no praise" medals are won, but the result says nothing about them. With "Off" no match is saved, so none are won.

## The list

~ marks those about the tide.

| Rank | Medal | What to do |
| --- | --- | --- |
| Bronze | Landfall | Win a match. |
| Bronze | Both Tides ~ | Win a match that ends at Ebb, and one that ends at Flood. |
| Bronze | Two Flags | Win with a NATO country, and with one of the Soviet Union. |
| Bronze | Turn of the Tide ~ | Take a vent at Ebb and one at Flood, and win that match. |
| Bronze | Beachcomber | Collect 10 wrecks in one match with bases, won or lost. |
| Bronze | New Owner | Take an enemy building with engineers, in a match won or lost. |
| Silver | Dry Boots ~ | Win on Medium or better after a whole Flood, losing nothing to the sea. |
| Silver | The Sea as Ally ~ | Win on Medium or better. The sea takes a unit from the enemy, and none from you. |
| Silver | Sand and Sea ~ | Destroy 15 units at Ebb and 15 at Flood, and win on Medium or better. |
| Silver | Above the Waves ~ | Win on Medium or better with 5 buildings at work in the sea during one Flood. |
| Silver | Old Hands | Bring one unit to the highest rank on Medium or better, won or lost. |
| Silver | Five Shores | Win on five different maps, on Medium or better. |
| Gold | Hard Water | Win a match with bases against Hard or better. |
| Gold | Rock in the Surf ~ | Hold 5 vents through a whole Flood, and win on Hard or better. |
| Gold | High-Water Raid ~ | Destroy 5 enemy buildings during one Flood, and win on Hard or better. |
| Gold | Against the Current | Win for vents on Hard or better after you were 100 points behind. |
| Gold | From the Ruins | Win with bases on Hard or better, although you lost 4 buildings. |
| Gold | Ten Flags | Win with ten different countries, on Medium or better. |
| Pearl | Admiral of the Shore | Win a match with bases against an Admiral. |
| Pearl | Swift as the Tide ~ | Win with bases on Hard or better in less than 12 minutes. |
| Pearl | Nothing for the Sea ~ | Beat an Admiral with bases after a whole Flood, losing nothing to the sea. |
| Pearl | Not One Stone | Beat an Admiral with bases, without a building lost. |
| Pearl | Two to One | Win for vents against an Admiral, with at least twice his points. |
| Pearl | The Long Swell | Win five matches in a row on Hard or better. Easier ones do not count. |

## Can they all be won?

`dotnet run -c Release --project src/SpeedTest -- medals 14 Admiral` plays whole matches, with a computer in the place of the player, and says which medals each match would have brought.

All these numbers are from before Hard and Admiral got tougher units (see the [levels](object-reference.md#difficulty-levels)), so medals that need a win against them are rarer now.

With a computer on Hard or Admiral as the player, 437 matches on the normal sea and 126 on Slow, on Wadden Sea and White Sea, brought this:

- 18 of the 19 medals for a single match were won by a computer at least once, on each of the two seas. The rarest on the normal sea were Two to One (7 of 37 wins against an Admiral in matches for vents), The Sea as Ally (12 matches) and Old Hands (5). On Slow it was Swift as the Tide (1 of 34 wins with bases on Hard or better, in 11.9 minutes; on the normal sea the fastest took 8.8 minutes).
- **New Owner** never came up, because the computer takes no buildings with engineers. `WitnessTests` plays it.
- **The Long Swell** came up by itself. **Both Tides, Two Flags, Five Shores and Ten Flags** need several matches and ask for nothing else than wins.

These numbers also changed the medals. A first version of The Sea as Ally asked for four enemy units, and no computer ever loses that many to the sea. Another medal asked for a win after the enemy had fired a weapon of mass destruction. In 113 wins with bases that did not happen once, so From the Ruins took its place. Nothing for the Sea first asked for two whole Floods. On Slow these take 29 minutes, and nobody should have to wait with a win.

## For builders

| Code | What it does |
| --- | --- |
| `src/Record/Medal.cs` | All medals with their conditions, and `Medal.Count` |
| `src/Record/PlayedDeeds.cs` | Facts that the end of a match no longer shows |
| `src/Record/Witness.cs` | Counts them during a match. It only reads, so a match goes the same way with and without it |
| `RecordBook.Medals`, `RecordBook.WonBy` | How far each one is, and what a match has brought |
| `game/MedalArt.cs` | Their pictures |
| `tests/Rules.Tests/MedalTests.cs` | For each medal: the least that wins it, and what falls one step short |
| `tests/Rules.Tests/WitnessTests.cs` | The facts, in matches that are really played |

**A new medal** is one entry in `Medal.All`, at the end of its rank, and a picture for its id. An id never changes. If it asks for something new, that is a new property of `PlayedDeeds` that is **null at first**, because old lines do not know it. The numbers there now are never null: every match with a witness has them.

- **Survival** brings a `Kind` and a fact of its own, for example the best wave. Its end should be a `Result` of its own and not `lost`, because nearly every such match ends in defeat. The Long Swell only counts matches with bases and for vents.
- **The daily challenge** needs the day as a fact of the match. A medal for a row of days is a counter like `Row`.
- **King of the harbour** works with the medals that are there. "Beat three enemies alone" can be built from `Players`.
- **More than two teams:** the event `Destroyed` says which player did it, and with more than two teams `Witness.NoteEvents` counts only what the own team destroyed. With two teams every loss of the enemy counts.
- **Save and load:** a [saved match](saves.md) holds the `Witness` with all its fields, also new ones, so a loaded match counts like any other. It counts once: the first end of a match is the one that wins medals. `PlayedMatch.WentBack` says how often the player loaded an earlier moment. The medals that are there do not ask for it. One that has to be won in one go asks for `WentBack == 0` in its condition.
- **Another speed of the sea** needs nothing here: `PlayedMatch.Clock` and the witness ask `SeaClock`. A name that this version does not know counts as a sea that stands still.
