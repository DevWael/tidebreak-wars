# A third stranger, one evening with 0.26

Played with `tools/hand.py` from pictures only, as somebody who knows Red Alert 3 and has never seen this game. A helper, a stranger too, played the matches with a friend, the eight teams and the missions on the same machine. For version 0.27.

**What makes this weaker than a person.** The machine has no graphics card, so quiet stretches were jumped over (`jump`), and a jump swallows alarms. "Nothing told me" is only written here where that is not the reason. All four matches of my own were played slowly and with few hands, as by a person of middling skill at best.

## The evening

| Played | How it ended |
| --- | --- |
| Russia against France, Hard, Great Delta | In effect lost: main building gone about 15:30, stopped at 15:55. Four spies, no theft |
| **Last battle of a Medium war**, Germany, as usual | **Lost at about 18:00** |
| **The same, badly on purpose** | **Lost at about 16:00.** The ally then held out alone against three, and at 39:43 it was still open |
| France against North Korea, Medium, Sunken Harbour, on the repaired state | Two spies, one theft finished. Stopped at 10:00 with my base falling |
| The Mount and The Parcel, Easy (helper) | Won, 6:21 and 8:47 |
| Two against two, Medium, Storm Coast (helper) | Lost at about 22:40 |
| Eight teams, Easy, Storm Coast (helper) | Stopped at 20:09, alive, 6 of 8 left |

## The last battle

**How hard?** For me too hard for a war on Medium, both times for the same reason: whoever leads the others plays one level above, on Hard, and at the first high water comes with 9 and with 16 warships into the lake beside my main building. It fell at about 14:00 and at 10:30. I saw them when they were there. In the first one I had also lost my first army in a rush at 2:55.

**It is not the strength.** With the same rules and a computer in the place of the player (Medium wars, state of 0.26, limit 45 minutes):

| In my place | Battles | Won | Of these only on points at the limit | Minutes |
| --- | --- | --- | --- | --- |
| Easy | 12 | 8 | 2 | 17 to 45 |
| Medium | 4 | 4 | 0 | 12 to 24 |

So a computer that looks everywhere at once wins it, and a person who looks at one place can lose it at the first high water. This was before ships reached further at high water; how it is with that rule is not known.

**Who gives up, and does one understand why?** Neither of my battles got that far. The star and "Destroy the base of Qiao Ruolan" were clear at once, but that all others give up with her was written nowhere. Now the card says it.

**After a defeat:** the region that the card had named goes to her, the same battle can be fought again at once. Clear and fair.

![Sixteen warships beside my main building, minute 9:41](../design/shots/third-stranger-fleet.jpg)

## The thefts

- **Power station:** the only one that was finished. A sign with 28 seconds stands over it. Understood without help.
- **Refinery, factory, radar:** never finished. What each would give stands at the mouse ("rob it: +800"), and that is enough to understand it.
- **What it costs:** seven spies, about 4,400 money. They died beside a turret, in a crowd of tanks, under aircraft and in an ambush. After the third a person stops buying them.
- **An enemy spy:** none seen in any of the matches. Whether one can be stopped in time is not known.

![0:20 on the clock of the French missiles, the spy is near, the mouse promises it, and she stands still](../design/shots/third-stranger-stands.jpg)

## What was bad, worst first

| | What happened | Now |
| --- | --- | --- |
| 1 | **The spy stands still.** A building in deep water says "rob it: its clock starts again", the order is taken, and she does not move. 20 seconds later the missiles come | She swims to its wall. `World.WorkPlace`, `SpyTests` |
| 2 | The fleet in the lake, twice | Told to the thread of the sea |
| 3 | **Both gold fields empty after ten minutes**, the trucks drive a quarter of the map, money 0, "Work stopped", nothing says why. The helper met the same after eight minutes | Told to the thread about the middle of a match |
| 4 | "rob it: +800" stands only over a building in sight, not over the remembered one that a spy is sent to | Over both |
| 5 | The key for the whole army takes the spy along into the battle | He stays with his work |
| 6 | A click on the mask over a spy chooses nobody, and in a crowd he cannot be found otherwise | It takes him, also when two stand close together |
| 7 | A spy "cannot fight" and has the keys Attack-move and Guard | Only the keys that he can use |
| 8 | New war: another country brings more enemies, the panel moves, the press on Medium meets nothing, and the war begins on Hard | The panel keeps its place |
| 9 | The card of the last battle does not say that all give up with the leader | "Beat this one: all give up" |
| 10 | "None of yours in danger" while the missile burns the base of my friend | "Your ally is in danger" |
| 11 | **The small map stays all cloud** over land that is known: in most of our matches | Repaired. It happened with less than four pictures a second: the painting of the clouds never went on. On a usual computer nobody has seen it for long. `Fog.PaintMap` |
| 12 | "Alt+W" is printed over the word "Wall" | Only in the card under the mouse |

![The way of the spy round her mines, three signs, 3:11 left](../design/shots/third-stranger-way.jpg)

## Open

- YOU ARE OUT: whoever leaves a last battle there does not learn that his war goes on from the last save. The ally fights on, but nobody will watch for half an hour.
- One is out when nothing is left that makes units, also with a giant and several buildings alive. The game does not say this rule. Seen once, by the helper.
- The whole army mixes ships, tanks and what swims, and half of it waits for the sea.
- A mission holds for two or three minutes with nothing to do, on Easy.
- First Shift lies behind three other missions, so it was not played.
- The list of coasts does not show which are large.
- Seen once and not looked into: the curve on the last page ended at 11:00 after a match of 22:40; own tanks red and their small pictures blue in The Parcel.

## The best

1. Three numbered signs through the shallow water, round her mines, "there in 0:26", 3:11 on the missiles.
2. The friend: his tanks come over the hill at dusk without being asked, and stand like a wall in my empty base.
3. The white line on the ground, ten seconds before the sea is there. No word needed.
4. Main building lost: I sell both factories, and that pays the new one.
5. A giant walks over the dry sea bed and takes Ukraine apart (eight teams).
6. "5 ships would wait for deep water, there in 10:26." No other game tells me that.

**Would I play again tomorrow?** The last battle, yes, and with eyes on the sea. Spies, no.

**Matches from before:** a computer can now rob a building in the water too, so a match with spies can go another way than in 0.26.
