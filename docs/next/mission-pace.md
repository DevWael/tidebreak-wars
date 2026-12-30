# Missions without waiting

People who played the missions wrote the same thing again and again: "The Mount" is seven of nine minutes waiting, mission 2.1 asks for a hold of nine minutes, in "The Parcel" the box of the speaker lies over the place of the goal. Your branch: `mission-pace`. The rules for all threads: [rules.md](rules.md).

**Measure first.** For all missions of the five campaigns (`data/missions/*.json`, with the pilot of `MissionPilot`): for each minute, does the player have something to do, to decide or to see? Write a table: mission, length, minutes with nothing, the longest gap. Then play the five worst yourself with `tools/hand.py`.

**Then repair from the top.** A gap over a minute gets something small that belongs to the story: a landing that comes, a truck to be saved, a gun to be taken, a choice between two places, or it is simply cut out. Shorter is better than fuller. What people say comes when something happens and not in a row. No box may cover the goal: look at each mission's first minute, at its goals and its end in a picture.

**A mission has one thing one tells a friend about.** Name it for each of them. Where there is none, or nobody can see it, that is the next repair. Five good ones at most, no rebuilding of all.

**Must hold:** every mission can be won on each level and is lost by whoever does nothing (`MissionPlayTests`, `StationTwelveMissionTests` and the others); saves; matches with a friend. No new spoken lines, except where a line falls away: the voices are recorded. New texts are few and go through the languages.

**Not yours:** CONQUEST (thread whole-war), sharp battles, balance. Your page is `docs/mission-pace.md`, with the table before and after. It comes with 0.26 if the first five are ready by about 17:30 UTC, else with 0.27. Report with the hash.
