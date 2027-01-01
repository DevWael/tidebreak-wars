# Ships that live

The brief is [next/ships-alive.md](next/ships-alive.md). All of it is for the eye: speed, ways, sight and where a ship can sail are as before.

![Groundswell, Sea Tigers and Moray, before and now](long-run/ships-first.jpg)

## The twelve worst faults

Named by a fresh judge who saw 22 sheets of the state before (`tools/ships.py`). January 1, 2027.

| | Fault | Who |
| --- | --- | --- |
| 1 | The dived submarines are not dived: deck and sides stand dry over the sea | Pike, Moray |
| 2 | Crew stands on a submarine that is under water | Pike, Moray |
| 3 | No contact with the sea: no foam, no bow wave | Sea Tigers |
| 4 | A wake of three dotted strips, like tyre tracks | Sea Tigers |
| 5 | Foam at rest lies ahead of the bow, as if they sailed | Pike, Moray, Night Net, Lenj boat, Black Ice |
| 6 | At night the glints of the waves are brighter than the hulls | all, the small ones most |
| 7 | No light on the water at night | Night Net, Sea Tigers, Pike, Moray |
| 8 | Spray in round puffs that belong to nothing | Ricochet |
| 9 | Great funnels without smoke, also at the start | Groundswell, Oxcart, Black Ice, Hearthlight |
| 10 | The waves at bow and side are white dashes | Dovecote, Seawall, Beeline, Hearthlight, Lamplighter |
| 11 | Heavy and light ships lie equally level in curves and when they stop | Saltkeep, Seawall, Dovecote, Groundswell, Oxcart |
| 12 | Flags and sails do not care how fast the ship goes | Lamplighter, Splinter, Coxswain, Bristler, Lenj |

All are repaired but these: number 6 belongs to the water and not to the ships. Number 7: whoever hides carries no lamp, and that is a rule; now their foam glows a little at night. Number 12: flags hang at rest and stand stiff at speed, but they always show their front ([countries.md](countries.md)), and sails are as before.

## What one sees now

| | |
| --- | --- |
| **Under water** | The whole dark body of one's own submarine, the deeper the fainter, foam around the tower and a narrow wake. From high up its back has the colour of its side, and there is a pale arrow on the bow: a player has to see at once where it is, whose, and which way it goes. Nobody stands on it. Of one that hides from the player nothing at all is drawn |
| **At rest** | A pump runs for some seconds and rests. Funnels smoke thinly. A lamp on the bridge talks now and then. Guns look a little to one side. Birds follow Dovecote and Lenj. Nets drip |
| **Only this one** | Light creeps along the coils of Beeline. Cold air falls down the side of Black Ice. Ninelink and Oxcart breathe out through the nose. The sun runs over the mirror of Noonday. Hearthlight loses sparks. Bristler sweats steam. Groundswell, Saltkeep, Lenj and Oxcart have washing on a line |
| **Start and stop** | The bow comes up and the smoke gets dark; at the stop the bow goes down and the ship runs into its own wave. Slowly and once over in a large hull, quickly in a small one |
| **Curve** | A large ship leans out of it, a light boat lies down into it. Foam stands at the bow on the one side and at the stern on the other |
| **Under way** | White water stands at the stem, the two arms are whole lines, and two screws leave two streams that run into one. A narrow hull leaves one |
| **At the line** | The side is wet up to the last wave, not the deck |
| **Sea to land** | A hull that glides or swims presses spray out to both sides, comes up wet and drips until it is dry. Drawbridge and Oxcart push foam up the beach and pull it back with them |

![Sea Tigers, Groundswell and Splinter under way, before and now](long-run/ships-sail.jpg)

![Pike from near, and from 205 m by day and at night, before and now](long-run/ships-below.jpg)

## How it works

| File | What it has |
| --- | --- |
| `game/ShipLife.cs` | The table of who smokes, pumps, talks and has birds; streams of water and birds, one drawing each |
| `game/Battle.ShipLife.cs` | When each of it happens, what only one ship does, and the way over the shore |
| `game/Sailing.Weight.cs` | Bow, lean, how deep it lies and how wet it is |
| `game/Sailing.Below.cs`, `game/hull_below.gdshader` | The body of a submarine, drawn over the sea |
| `game/hull_wet.gdshaderinc` | The wet band of the hull, without a look into a picture |
| `game/hull_line.gdshader`, `game/hull_wave.gdshader` | The line at the hull, bow wave, arms and screws |
| `game/runoff.gdshader` | One bent strip of water |
| `game/Effects.Ships.cs` | Smoke, spray, cold air, sparks |
| `game/Inspect.Ships.cs`, `tools/ships.py` | The pictures of every ship, and two versions side by side |

**A new ship needs one line** in the table of `ShipLife.cs`; the self-test asks for it. Wake, lean, wet side and foam come from its model.

**How high a ship is drawn is not how it floats.** A ship counts as aground when it lies too high. So `Battle.Rides` takes off what its wings and its own weight lift it. Without that Groundswell lost its bow wave at full speed.

**Nothing may give away a submarine that hides.** All of this asks the picture that the player has of the match (`Battle.Now`), and a hidden one is not in it. The self-test sinks one of the enemy and counts bodies and lines of foam.

**A hold that is open may not lean.** The decks of Drawbridge and Oxcart lie less than a meter over the sea. They lean and pitch less than half as far as other ships and lie no deeper, or the sea stands in the hold.

## What a judge said who did not know which is which

Forty-six sheets, 171 rows of two pictures, mixed anew in each row (`tools/ships.py pairs ... --blind=SEED`): **the new one in 124 rows, no difference in 28, the old one in 19.** All rows of Sea Tigers went to the new one, and none of Coxswain, Dovecote, Groundswell, Lamplighter, Ninelink, Noonday, Ricochet, Bristler, Skiff and Lenj boat to the old one. Marks for the better side: 7.5 or 8 for most, 7 for the two submarines, 6 for Ricochet and the Lenj boat.

Where the old one won, this was changed afterwards, and no judge has seen that:

| What was better before | What was done |
| --- | --- |
| At rest more foam and a darker line at the hull (7 rows) | More of both |
| Submarines: the bow is lost, too dark at night (7 rows) | Less faint, a pale edge and an arrow on the bow, more light at night |
| The sea stood in the hold of Oxcart and Drawbridge (3 rows) | See above |
| The bow of Beeline at the start, a lamp on Splinter at night (2 rows) | Nothing |

## What it costs

Counted and timed with twenty ships and four boats in view at the usual height, half of them under way (`--weigh=fleet`, Storm Coast), and in the battle of 300. Before is the game without any of this.

| | Before | Now |
| --- | --- | --- |
| Looks into pictures for each point, twenty ships, High | 28.09 | 27.74 |
| The same, Low | 17.76 | 17.45 |
| Looks, battle of 300, High | 31.93 | 31.92 |
| See-through layers for each point, twenty ships / battle | 1.21 / 1.65 | 1.26 / 1.78 |
| Work of the processor for a picture, middle of five runs each | 2.48 ms | 2.59 ms |
| Calls to draw, twenty ships | 179 | 181 |

The looks were won back in the water around the hulls: where neither foam nor a wave can be seen, `hull_wave.gdshader` and `hull_line.gdshader` look into no picture any more. Where a pump sits and where a hull drips is read from the coarse model, for one ship in a picture at most.

On Low the looks were counted before the last of these steps, which takes away more.

## What is not proven

- There is no graphics card here: looks are counted, and how long a real card needs was not measured.
- The pictures stand still. How smoke, flags, lean and pumps move was not judged by anybody but by numbers in the self-test.
- What was changed after the judge (above) was seen only by the one who made it.
- At night the white glints of the sea are still brighter than many a wake. They belong to the water.
- Ricochet stays the weakest: it stands on its wings, and the water under it does little.
