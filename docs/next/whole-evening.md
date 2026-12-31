# Brief: one evening with 0.30

Read [rules.md](rules.md) first. In 0.30 more came together at once than ever before: living vehicles, a new sea, villages and fields, buildings that rise and work, soldiers who differ, new guns, new rules for queues and orders. Each thread looked at its own part. Nobody has played it all together. That is your task: play as the owner does and find what spoils the evening.

**The owner** plays Red Alert 3, uses keys and mouse like there, plays on a MacBook and a large screen, sets the picture to High, likes unlimited money, large coasts with many players, big armies and big weapons, and plays with friends in the same house. He stopped playing once because the game froze every few seconds with many units.

**The hand:** `tools/hand.py` (how it is used: [../player.md](../player.md)). It clicks, drags and presses keys in the real game and stops it while you think.

1. **Play, by eye:** a usual match against Hard on a large coast from the first building to the end; one with unlimited money against Admiral, with a large army and the big weapons; one match on water; one at night in a storm; one mission; one hour of survival, faster if the hand allows. The newest shared branch each time.
2. **Write down at once** what you wanted, what you pressed, what happened, with a picture. Above all: where something looks broken where two new things meet (crews in the air, units that sink or float, dust over a village, fields inside a base, snow on fire, smoke that hides the fight, a unit one cannot find or name, a colour of a side one cannot tell); where a unit does not do what it was told; where a click hits the wrong thing; where the eye does not know what is important; where a text is wrong or cut off.
3. **Then the list of the twenty worst, worst first,** and repair from the top, small and in the style of the game. What belongs to a running thread goes to the coordinating session with the picture and one sentence.
4. **Stops:** the part of the tests about stalls and `tools/costs.py` belong to `swift`; but any moment in which the time of a tick jumps (six Admirals, 600 units, minute 20) is yours to find, with the tool `ticks`.
5. **Save, load, replay, two players:** each once with the new things in view, in the middle of a fight. A replay must end as the match did.

Rules of this work: no helper lines, no new messages, no cards. New texts only through `T("…")`. No new features: this version has enough of them. Do not play for beauty, that is done by others.

**First sign of life:** the first match and its list, after about an hour, with the hash if something is repaired already. The page of this work is `docs/whole-evening.md`. Repairs come in small commits, so that they can be joined into 0.30 at any time; the end of 0.30 is about 14:30 UTC, the rest goes into the next version.
