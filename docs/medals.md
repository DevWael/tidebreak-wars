# Medals

There are 24 medals in four ranks: bronze, silver, gold and pearl. They stand on the page YOUR RECORD, each with its condition and how far you are. A new one shows on the result of the match that brought it.

## The rules for all of them

- Only finished matches count, as for [your record](record.md). Medals are counted from the saved matches again each time. No total is saved, so deleting the record deletes the medals too.
- Most silver medals ask for Medium or better, and the gold and pearl ones for Hard or an Admiral. With several enemies the level of the best one counts, and your side may not have more players than all enemies together.
- A medal about the tide needs a sea that moves. A slower sea is fine, one that stands still is not.
- What was won stays won. Later defeats take nothing away.
- Matches from before the medals count as far as their saved facts go. They do not know some things, such as wrecks or lost buildings, so they cannot win a medal that asks for these.
- Settings, Gameplay, "Your record": with "On, no praise" medals are won, but the result says nothing about them. With "Off" no match is saved, so none are won.

## The list

~ marks those about the tide.

| Rank | Medal | What to do |
| --- | --- | --- |
| Bronze | Landfall | Win a match. |
| Bronze | Both Tides ~ | Win a match that ends at Ebb, and one that ends at Flood. |
| Bronze | Two Flags | Win with a country of NATO, and with one of the Soviet Union. |
| Bronze | Turn of the Tide ~ | Take a vent at Ebb and one at Flood, and win that match. |
| Bronze | Beachcomber | Collect 10 wrecks in one match with bases. |
| Bronze | New Owner | Take an enemy building with engineers. |
| Silver | Dry Boots ~ | Win on Medium after a whole Flood, without a unit lost to the sea. |
| Silver | The Sea as Ally ~ | Win on Medium while the sea takes a unit from the enemy, and none from you. |
| Silver | Sand and Sea ~ | Shoot down 15 units at Ebb and 15 at Flood, and win that match on Medium. |
| Silver | Above the Waves ~ | Win on Medium with 5 buildings at work in the sea during one Flood. |
| Silver | Old Hands | Lead one crew to the highest level in a match on Medium. |
| Silver | Five Shores | Win on five different maps, on Medium or better. |
| Gold | Hard Water | Win a match with bases on Hard. |
| Gold | Rock in the Surf ~ | Hold 5 vents from the first to the last moment of a Flood, and win on Hard. |
| Gold | High-Water Raid ~ | Destroy 5 enemy buildings during one Flood, and win on Hard. |
| Gold | Against the Current | Win a match for vents on Hard after you were 100 points behind. |
| Gold | From the Ruins | Win with bases on Hard, although you lost 4 buildings on the way. |
| Gold | Ten Flags | Win with ten different countries, on Medium or better. |
| Pearl | Admiral of the Shore | Win a match with bases against an Admiral. |
| Pearl | Before the Second Flood ~ | Win with bases on Hard in less than 12 minutes. Then a normal sea has only come once. |
| Pearl | Nothing for the Sea ~ | Beat an Admiral through two whole Floods, without a unit lost to the sea. |
| Pearl | Not One Stone | Beat an Admiral with bases, without a building lost. |
| Pearl | Two to One | Win a match for vents against an Admiral with twice his points. |
| Pearl | The Long Swell | Win five matches in a row on Hard or better. Easier ones do not count. |

## Can they all be won?

`dotnet run -c Release --project src/SpeedTest -- medals 14 Admiral` plays whole matches, with a computer in the place of the player, and says which medals each match would have brought.

In 437 such matches on two maps, with a computer on Hard or Admiral as the player:

- 18 of the 19 medals for a single match were won by a computer at least once. The rarest were Two to One (7 of 37 wins against an Admiral in matches for vents), The Sea as Ally (12 matches) and Old Hands (5).
- **New Owner** never came up, because the computer takes no buildings with engineers. `WitnessTests` plays it.
- **Before the Second Flood** was won in 12 matches. The fastest win on Hard took 8.8 minutes.
- **The Long Swell** came up by itself. **Both Tides, Two Flags, Five Shores and Ten Flags** need several matches and ask for nothing else than wins.

These numbers also changed the medals. A first version of The Sea as Ally asked for four enemy units, and no computer ever loses that many to the sea. Another medal asked for a win after the enemy had fired a weapon of mass destruction. In 113 wins with bases that did not happen once, so From the Ruins took its place.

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

- **Survival** brings a `Kind` and a fact of its own, for example the best wave. A result other than `won` is fine for medals that do not ask for a win.
- **The daily challenge** needs the day as a fact of the match. A medal for a row of days is a counter like `Row`.
- **King of the harbour** and **up to eight teams** work with the medals that are there: enemies are everybody on another team. "Beat three enemies alone" can be built from `Players`.
- **Save and load** has to save the `Witness` with the match. A witness that has missed a single tick says that it knows nothing, and the match then counts like an old one.
- **Another speed of the sea** needs its number in `PlayedMatch.SeaSlower`. A name that is not there counts as a sea that stands still.
