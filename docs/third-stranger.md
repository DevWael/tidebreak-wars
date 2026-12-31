# A third stranger, one evening with 0.26

Played with `tools/hand.py` from pictures only, as somebody who knows Red Alert 3 and has never seen this game. A helper, a stranger too, played the matches with a friend, the eight teams and the missions on the same machine. For version 0.27.

**What makes this weaker than a person.** The machine has no graphics card, so quiet stretches were jumped over (`jump`), and a jump swallows alarms. "Nothing told me" is only written here where that is not the reason. All my own matches were played slowly and with few hands, as by a person of middling skill at best.

## The evening

| Played | How it ended |
| --- | --- |
| Russia against France, Hard, Great Delta | In effect lost: main building gone about 15:30, stopped at 15:55. Four spies, no theft |
| **Last battle of a Medium war**, Germany, as usual | **Lost at about 18:00** |
| **The same, badly on purpose** | **Lost at about 16:00.** The ally then held out alone against three, and at 39:43 it was still open |
| France against North Korea, Medium, Sunken Harbour, on the repaired state | Two spies, one theft finished. Stopped at 10:00 with my base falling |
| **Last battle of the same Medium war, on the repaired state** | **Won, at the first try, after about 50 minutes** |
| France against China, Easy, Sunken Harbour, only for thefts | Three spies, three thefts. Stopped at 10:40 |
| The Mount and The Parcel, Easy (helper) | Won, 6:21 and 8:47 |
| Two against two, Medium, Storm Coast (helper) | Lost at about 22:40 |
| Eight teams, Easy, Storm Coast (helper) | Stopped at 20:09, alive, 6 of 8 left |

## The last battle

**In 0.26 it was too hard on Medium,** both times for the same reason. Whoever leads the others plays one level above the war, on Hard, and came at the first high water with 9 and with 16 warships into the lake beside my main building. It fell at about 14:00 and at 10:30.

**What is different now,** only in a last battle against persons (`Builder.Leader.cs`):

| The war has come to | Her ships | Her whole army |
| --- | --- | --- |
| Easy, Medium | At first a visit of at most three. From the second high water at most six, and one more every three minutes | Smaller until the second high water, then more every minute |
| Hard | At most six until the second high water, then as many as she likes | As before |
| Admiral | As before | As before |

- **Fewer ships alone made it no easier.** Her money then came over land. That is why the army is smaller too.
- **The ally sails out** to ships that lie off your shore, and not only off his own.
- **The goal says it:** "Beat this one: all give up" on the card, "Destroy the base of ...: then all give up" in the pause.
- **YOU ARE OUT** says "If you leave, this battle waits on the map". Leaving costs no region. Only GIVE UP on the map does.

**Played again as usual, and won.** At 6:11 two of her ships came at dusk, the boats of my ally were in the lake in the same moment, and both sank. No fleet at the first high water. I burnt her yard at 17:50, so none came at the second one either. My first attack broke under a giant and an airship, my main building fell at 22:15, and I put up another. At 36:01 hers fell to my Thunder Gun. She put up a new one too, and it took 14 more minutes until the last foundry was down.

![6:11, the visit: two of her ships, and the boats of my ally are there already](../design/shots/third-stranger-visit.jpg)

![48:44, my ally's drones in her base, shortly before the end](../design/shots/third-stranger-end.jpg)

**Measured** with somebody in the place of the player who builds a little of everything and sends it in one go (the beginner of the match tool), last battles of Medium wars, at most 45 minutes. `lastfleet 16 Medium`:

| 32 battles, newest state | Her army as in 0.26 | Now |
| --- | --- | --- |
| Won | 19 | 24 |
| Lost, or open after 45 minutes | 2 and 11 | 2 and 6 |
| Somebody whose own base is gone, the ally fights on | 21 | 17 |
| The same before minute 16 | 10 | 5 |
| What her ships and those with her destroyed of his buildings, in money, each battle | 3,800 | 1,700 |

So it is easier, but not easy: in half of them his own base still falls, and the ally wins it. Most of the danger comes over land and by air now. The two columns share a friend who comes sooner than in 0.26 (thread about the middle of a match): without him it was 5 against 12 of 16. Hard was only looked at (8 battles with Medium in the player's place: 1 won, 3 open, 4 lost), not compared.

**Who gives up, and does one understand why?** Yes, now. But it is her whole base that has to fall, everything that makes something, and not only the main building.

**After a defeat:** the region that the card had named goes to her, the same battle can be fought again at once. Clear and fair.

## The thefts

- **Power station:** the only one that was finished. A sign with 28 seconds stands over it. Understood without help.
- **Refinery, foundry, tech works:** in the last match all three in one minute, with three spies against Easy. "Stolen: 800" and a bag over the refinery, a sign with a clock over the other two, and at the mouse when it can be robbed again. Understood without help.
- **The way** round a turret is two presses, and it stands on the ground with a number.
- **"The next unit is yours"** gave me nothing: the foundry built nothing in the 90 seconds.
- **What it costs:** on Medium and Hard seven spies, about 4,400 money, for one theft. They died beside a turret, in a crowd of tanks, under aircraft and in an ambush. After the third a person stops buying them. On Easy it is a joy.
- **An enemy spy:** none seen in any of the matches. Whether one can be stopped in time is not known.

![8:40, three spies at the refinery: stolen, 800](../design/shots/third-stranger-stolen.jpg)

## What was bad, worst first

| | What happened | Now |
| --- | --- | --- |
| 1 | **The spy stands still.** A building in deep water says "rob it: its clock starts again", the order is taken, and she does not move, with 0:20 left on the missiles | She swims to its wall. `World.WorkPlace`, `SpyTests` |
| 2 | The fleet in the lake, twice | Comes later and smaller: see above |
| 3 | **Both gold fields empty after ten minutes**, the trucks drive a quarter of the map, money 0, "Work stopped", nothing says why. The helper met the same after eight minutes | Told to the thread about the middle of a match |
| 4 | "rob it: +800" stands only over a building in sight, not over the remembered one that a spy is sent to | Over both |
| 5 | The key for the whole army takes the spy along into the battle | He stays with his work |
| 6 | A click on the mask over a spy chooses nobody, and in a crowd he cannot be found otherwise | It takes him, also when two stand close together |
| 7 | A spy "cannot fight" and has the keys Attack-move and Guard | Neither these two nor the other stances |
| 8 | New war: another country brings more enemies, the panel moves, the press on Medium meets nothing, and the war begins on Hard | The panel keeps its place |
| 9 | The card of the last battle does not say that all give up with the leader | "Beat this one: all give up" |
| 10 | "None of yours in danger" while the missile burns the base of my friend | "Your ally is in danger" |
| 11 | **The small map stays all cloud** over land that is known: in most of our matches | Repaired. It happened with less than four pictures a second: the painting of the clouds never went on. On a usual computer nobody has seen it for long. `Fog.PaintMap` |
| 12 | **SELL sells at once what is chosen, and a new main building chooses itself.** I wanted to sell the barracks and sold the main building that I had just paid with my last money | With the main building chosen SELL only takes the tool, and a click sells |
| 13 | "Alt+W" is printed over the word "Wall" | Only in the card under the mouse |

## Open

- The fleet at the second high water: not seen by hand, because I had burnt her yard. Measured only.
- A last battle that goes back and forth takes 50 minutes. Whoever loses the main building puts up another one, she too.
- One is out when nothing is left that makes units, also with a giant and several buildings alive. The game does not say this rule. Seen once, by the helper.
- The whole army mixes ships, tanks and what swims, and half of it waits for the sea.
- A mission holds for two or three minutes with nothing to do, on Easy.
- First Shift lies behind three other missions, so it was not played.
- The list of coasts does not show which are large.
- Seen once and not looked into: the curve on the last page ended at 11:00 after a match of 22:40; own tanks red and their small pictures blue in The Parcel.

## The best

1. 22:15 in the third last battle: her giant burns beside my lake, brought down by five tanks, six paratroopers and my friend, and his own giant walks in from the west.
2. Numbered signs through the shallow water, round her mines, "there in 0:26", 3:11 on the missiles.
3. The friend: his tanks come over the hill at dusk without being asked, and stand like a wall in my empty base.
4. The white line on the ground, ten seconds before the sea is there. No word needed.
5. Main building lost: I sell both factories, and that pays the new one.
6. A giant walks over the dry sea bed and takes Ukraine apart (eight teams).
7. "5 ships would wait for deep water, there in 10:26." No other game tells me that.

**Would I play again tomorrow?** The last battle, yes: it is the best that this game has. Spies on Easy, yes. On Medium, no.

**Matches from before:** a computer can now rob a building in the water too, so a match with spies can go another way than in 0.26. Last battles against persons go another way. All others are the same.
