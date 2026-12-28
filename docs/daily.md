# Daily challenge

Every day one match for everybody: your country, the map, the enemy, and one or two special rules. It is worked out from the date, without a network. This page says how a day is made, why it was decided so, and how to be sure that a day can be won.

## For players

- **The card "Daily challenge"** on the first screen shows the map, the special rules, who plays against whom, and a tick with your time once it is won. It opens the calendar with today chosen, and PLAY starts it.
- **CALENDAR** has every day since December 1, 2026. A won day is gold and has your best time. Any older day can still be played.
- **The row** counts the won days one after the other. As long as today is not won, the row up to yesterday stands.
- The week goes from easy to hard: Easy on Monday and Tuesday, Medium on Wednesday and Thursday, Hard on Friday and Saturday, Admiral on Sunday. Against three teams at once it is one level less.

## The special rules

All of them are made of what every match can have.

| On the screen | What it is |
| --- | --- |
| King of the harbour | The kind of match: [harbour.md](harbour.md) |
| Vents only | The kind of match |
| Fast sea | The normal tide of 8 minutes. The other days have the slow sea of 16, like every new match |
| Low water, high water | No tide |
| Unlimited money | As in the set-up, for the computer too |
| Little money | 3,000 brine-fire at the start and not 6,000: enough for a power plant, an extractor and barracks |
| No big weapons | As in the set-up |
| No aircraft, no ships, no towers | Nobody can build them (`MatchSetup.Forbidden`). The build menu does not show them |
| Map open | As in the set-up |
| Two against two | A computer as good as the enemies is your ally |
| Four teams | Everybody against everybody |

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| Which day is it? | The one of your own calendar | Midnight is midnight. Two people in two countries have the same match on the same date |
| Is a day won later worth less? | No. It is gold, and it counts for the row | What the calendar shows is what counts. No small print |
| What is the best of a day? | The fastest win without going back to a save. A win with a save is gold too, but has no time | The same rule as for all best times: [record.md](record.md) |
| Do its times count among all others? | They are measured only against the same day | "No aircraft" is another match |
| Can the level be chosen? | No | One match for everybody. The week has something for each |
| Survival? | Not as a day | A match there takes 40 minutes and more, and its best is a wave and not a time |
| Whose colour? | Yours, as on the set-up | It changes nothing in the match |

## How a day is made

`game/Daily.cs`. `Daily.Of(date)` asks only the date. The country, the map and the first special rule come from packs of cards, so all of them come round. Nothing comes on two days running. The dice are its own, because those of .NET may roll otherwise in a later version.

- `Suits` keeps a day from taking away what your country is good at: no "No aircraft" for the United States, no "No ships" for North Korea.
- `Fit` says which two go together. High water needs ships and aircraft, or nobody reaches anybody. Vents only has nothing to buy.
- Start places are those of every small match: [maps.md](maps.md#which-start-places-a-small-match-gets).
- The maps are a list of their own in `game/Daily.cs`. A new map comes into the challenge only when it is written there, because that changes the days. Coral Isles, Amber Estuary and Ember Island are not in it yet.

- From January 9, 2027 on every fifth day is played on a new coast, which the game draws from a number (`Daily.CoastOf`). It takes the place of the map of that day, with dice of its own, so everything else of the day is as it would be without it. Five is no part of a week, so coasts come on easy days and on hard ones. The days before stay what they were. `Coast.Version` goes up when a number gets another land, and then these days change too.

**Whoever changes how a day is made changes days that people have played.** So does a change of the start places of a map or of the tables in `MatchChoice.Starts.cs`. The part `daily` of the self-test knows the first eight days of 2027 by heart, some on each map, and fails then: write the new ones there, and run the year again. A new map or a new special rule therefore begins at a date of its own.

**The start places change on February 1, 2027.** The four big maps were made fairer on December 28, 2026, and small matches got new lists of start places. Days before February 1 keep the old lists, which stand in `game/MatchChoice.OldStarts.cs`. When nobody plays those days any more, the file can go.

The day stands in `MatchSetup.Day` (20261227), so a save, a replay and a new start have it. The record keeps it as `PlayedMatch.Day`, and `src/Record/Days.cs` counts the days and the row.

## That every day can be won

**By calculation.** `game/DailyCheck.cs` lays out 366 days from December 1, 2026. For each it asks whether the special rules go together, whether something with a weapon gets from your base to every enemy, whether power plant, extractor, barracks and factory can be built and paid, and whether there is a harbour when it is about one. None of the 366 days failed (December 27, 2026).

**By playing.** Computers played every 10th day, 36 of them, so that every day of the week was there.

| In your place | Days | Won |
| --- | --- | --- |
| A computer one level better than the enemy, Monday to Saturday | 31 | 31 |
| A computer as good as the enemy, Monday to Saturday | 31 | 13, and 6 were open after 70 minutes |
| Admiral against Admiral, Sunday | 17 | 8 |

So on every day of the sample from Monday to Saturday the rules leave the way open to whoever plays a little better. For Sunday nobody better than Admiral exists, and 8 of 17 is about even. What a person does on these days has not been measured.

To do it again (without a picture; with a build made by `-p:Optimize=true` a year takes a few minutes):

```
godot --headless --path game -- --daily=366            a year: does every day have what a player needs?
godot --headless --path game -- --daily=play,0,7,28    computers play every 7th day, 28 of them
```
