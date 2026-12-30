# Spies

One man walks into your base. He looks like one of yours. A minute later your lights go out.

## The idea

Each union has one spy. To an enemy he looks like the simplest soldier of that enemy, and nobody shoots at his own soldiers. He goes to the door of a building, works there for a moment, and what he steals depends on the building. He needs one click, the one on the door.

![The two spies](../design/shots/spies-models.jpg)

**The two are not the same.**

| | Understudy (NATO) | Rusalka (Soviet Union) |
| --- | --- | --- |
| Who | An actor who never got the great part. Long coat with the uniforms of half the world as its lining, a hat, a make-up case | A diver. Rubber suit, brass on the chest, fur cap with a snorkel through it, fins on her back |
| How | **Comes out again.** After the theft he has to run, without his mask, and can go to the next door | **Comes out of the sea.** Deep water hides her from everybody but sonar. After the theft she is gone for good |
| Gives away | A single man who does not obey | The same, and wet footsteps for 20 seconds after the water |
| At the door | 3 seconds | 2 seconds |
| Price | 800 | 500 |

## What gives a spy away

1. **A scout drone** sees through every mask within 35 m. That is the answer that always works.
2. **A turret** sees through it within 14 m.
3. **A gate of the enemy** opens for him, but takes the mask off.
4. **Standing still** near an enemy building for 8 seconds. After five of them the warning begins, and the red line comes from that building.
5. **The door.** While he works on it he wears no mask: whoever stands there shoots him, and as long as he is hit he gets no further. So a building with soldiers beside it, or behind a wall with a gate, is hard.
6. **A hit,** also one that was meant for the ground.

Water does not take the mask off: a masked man may swim. Only Rusalka goes under.

**Before a scout or a turret finds him there are one and a half seconds.** Whoever leads him sees red dots where they look, and "Watched! Go away" over him. A red line runs over the ground from the one who looks towards him: when it arrives he is found, and it stays for four seconds, so that one sees who it was.

Without his mask everybody sees him for 10 seconds, and he runs half as fast again. Then he puts it on again, if nobody sees through it.

**The hint for a person who looks well:** he is one man where a squad has three, he has no bar, he does not obey. And every 6 seconds his mask slips for half a second: the hat shows, or the snorkel.

## What each building gives

| Building | What the thief gets | How long |
| --- | --- | --- |
| Refinery, extractor | 800 money (the owner of the building loses as much, if he has it) | at once |
| Power plant | All power of that player is out | 30 seconds |
| Radar | His small map stands still | 45 seconds |
| Main building | All his buildings, and what they make, are seen | 60 seconds |
| Barracks, factory, yard | The next unit that it makes drives to the thief | until it does, 90 seconds at most |
| Big weapon | Its clock begins again | at once |

Six signs, six things to remember. The same building cannot be robbed again for two minutes: new locks.

## What is felt

- **At the door** the Understudy bows, because nobody else claps. Rusalka leaves a puddle. The building answers: coins fly, the light goes out in one building after the other, a flash as from a camera.
- **The thief** reads three or four words at once, and a sign stands over the building as long as the theft works.
- **The robbed one** notices it two seconds later: the same sign in red, a few words, and a mark on the small map.
- **A stolen unit** carries a mask over its head for 12 seconds and drives to the base of the thief before the eyes of both.

| The mask slips | The light is out | Somebody looks at him |
| --- | --- | --- |
| ![](../design/shots/spies-slip.jpg) | ![](../design/shots/spies-power.jpg) | ![](../design/shots/spies-watched.jpg) |

## The computers

- **They send spies from Hard on,** one at a time, when their army is large enough, and not again within two and a half minutes. The door that is worth most and guarded least is chosen from what they have seen. For Rusalka they look for deep water beside it.
- **They look for spies from Medium on.** They know what a person can see: that a mask has slipped, near their own buildings. After some slips (Medium 5, Hard 4, Admiral 3) they send the nearest scout, and without one two squads shoot at the place. Easy does neither.
- With a frozen small map a computer sends no scouts, bombers and raids.

## Decisions

- **For the rules nobody sees a masked spy.** So no gun aims at him and no computer can cheat. The false rifleman is only in the picture of the player who is fooled.
- **Not in missions, not in survival, not on the isle.** The missions stay as hard as they are.
- **His mask holds in the water.** Else each swim would be his end.
- **As long as he is hit, his work at the door stands still,** but he does not begin again. Two squads beside a building save it, one stray shot does not.
- **The money comes in full,** also from somebody who has just spent all he had. A theft that gives nothing is no joke.
- **Giants are never stolen.**
- **Whoever wears a mask waits where he was told to.** He helps no building, steps aside for nobody and does not go home to be repaired. Without his mask he may.
- **They speak with the voice of the engineers for now.** Their own lines wait in `tools/sounds/voices/later/spies.md`.

## Numbers

Counted with `src/SpeedTest`: `spies 1v1 120 Hard who=half` and `armies 1v1 ... [nospies]`. One side of each match has spies, the other has none, by turns.

| Map | Side with spies won | Thefts a match, one side only | Found out a match |
| --- | --- | --- | --- |
| Wadden Sea (small) | 54 of 119 | 0.5 | about 1 |
| Storm Coast (large) | 15 of 32 (16 more had no winner after 40 minutes) | 2.9 | 6.3 |

- Computers win about as often with spies as without, perhaps a little less: over three counts on the small map it was 168 of 359.
- With the same matches on the small map no country moved by more than two or three wins of about 20.
- On Storm Coast the Soviet Union wins most matches without spies too (16 of 24). With spies on one side it was 57 of 69 in two counts. Watch this: it may be chance, and it may be Rusalka, who does best where there is much water.
- Two people who had never seen the game played with him. The first never finished a theft: that brought the warning, the red line, the running and more health. The second finished three.

## Tests

`tests/Rules.Tests/SpyTests.cs`, and `PARTS=spies tools/selftest.sh 1600x900 --shots=FOLDER --world` for the pictures.

The tool for ticks (`ticks minutes=12 teams=1v1v1v1v1v1v1v1`, eight rich Admirals, up to 8 spies at once): on average 3.1 and 3.3 ms with spies, 3.1 and 3.0 ms without. `tools/breaker.py spies` plays 20 minutes between two real programs over a bad network: three thefts, all fingerprints the same.
