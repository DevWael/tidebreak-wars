# Two friends in one house, one evening with 0.27

Karim has played Red Alert 3 for years. Mona plays such a game twice a year. Both were played with `tools/two.py` (two times `tools/hand.py`, joined over the local network) and only with what a person sees and can press. A helper played points 4 to 6 the same way. For version 0.28.

**What makes this weaker than two persons.** The machine has no graphics card: quiet stretches were jumped over, and a jump swallows alarms. The hands are slow. One player led both, so "they agreed without a word" was never put to the test. Results of single matches are no measure of strength.

## The evening

| Played | How it went |
| --- | --- |
| **The way in** | The host needs 8 to 10 presses, the guest 5. The guest has to know that somebody else has opened. When both opened, both waited for ever |
| **Two against two, Medium**, Storm Coast | At 8:20 both computers came to Mona. Her main building fell at 8:40, with her army away. She waited four minutes for 3,500 money while Karim had 3,292, later 4,814, and could give nothing. Out at 13:14. Karim fell at 19:37 |
| **The same, Hard** | 8:20 the first attack, 10:14 the second, both on Mona. Out about 13:43. Stopped at 17:32 with Karim's main building nearly gone |
| **CONQUEST, one region, Easy** (helper) | Two flags on one region: agreed at once. Then 24 minutes across the map without finding the enemy. Karim lost his main building at 26:51 and gave up. The next round was there after a new start |
| **Survival, Medium** (helper) | Wave 9 of 20 at 36:19, not lost. Karim's base fell at 33:34, he paid for a base vehicle, Mona built it and gave it to him: the best moment of the evening |
| **One against the other** (helper) | Karim looked for something that helps Mona and found nothing but a computer beside her. Stopped at 12:19, undecided |

**When is it decided?** At 8:40 on Medium, when the first main building falls. The end came five minutes later for Mona and eleven for Karim. All she could do in between was wait, and after it watch.

## What was bad, the worst first

| | What | Now |
| --- | --- | --- |
| 1 | A friend falls, and nobody can help. Then there is only watching | **Repaired.** Money, units and a base vehicle can be given, as in survival. Whoever has lost the last base plays on while a friend stands |
| 2 | After a new start CONTINUE put each of them alone into a copy of the battle | **Repaired.** CONTINUE never offers a match with friends. In Your matches it goes on together, each with his own army, or alone |
| 3 | Both press OPEN A MATCH and wait for each other | **Repaired.** One of them gets JOIN |
| 4 | A war begun together was gone when they stopped in its first battle | **Repaired.** It is written down when the battle begins |
| 5 | Nothing helps the weaker one in a match between friends | **Repaired.** The host presses on the friend: more money, 25, 50 or 100 percent. All see it at the table |
| 6 | A computer added to two who fight each other was an enemy of both, though it stood beside Mona | **Repaired.** It goes to Mona |
| 7 | The clock in the menu stood still while the match ran: 2.5 minutes lost | **Repaired.** It runs, and Pause in the menu stops the match for all |
| 8 | The next table had forgotten "together" and the level, and after a match the level could not be changed | **Repaired** |
| 9 | One gives up a round, and it is over for both | **Half.** The question says that it ends for all. The friend is still not asked |
| 10 | After READY the key said NOT READY | **Repaired:** WAIT FOR ME |
| 11 | The friend was red, like an enemy | **Repaired:** mint or green |
| 12 | Survival for two hides in RULES | **Repaired:** it stands in the list of who plays, and the way back too |
| 13 | On a large coast nothing leads to the enemy | **Repaired on Easy:** after six minutes the sign of the first match leads to the nearest enemy base, all friends to the same one, until somebody has seen it |

![Both have opened a match. Mona, in Arabic, gets the key that leads to Karim](../design/shots/fourth-stranger-both.jpg)

![Mona has no base any more. Both are told what helps, and she plays on](../design/shots/fourth-stranger-fallen.jpg)

![A saved match with friends: together, or alone](../design/shots/fourth-stranger-saved.jpg)

![Mona is back in it. It stands still until somebody presses play](../design/shots/fourth-stranger-again.jpg)

![More money for the weaker friend](../design/shots/fourth-stranger-money.jpg)

## Decisions

- **The rules of survival, and nothing new.** The keys, the card NO BASE and the crossed-out house were there. The friend's money stands below the name, red when the main building is gone: so nobody has to ask.
- **Only money, no tougher tanks.** A friend who wins because the shells of the other do less harm has not won. With more income the weaker one makes the same mistakes, but can pay for them.
- **Which matches are different from before:** those with two persons on one side, and only from the moment when somebody falls or gives. Until then they are the same to the last number (`FriendsTests`). All others are untouched.
- **START rests while the first one waits for a friend,** also with computers at the table, because the next table comes with them. Whoever wants no friend closes the chair.
- **The time of a tick** with six and with eight computers is the same as before, and so is the match.
- **A saved match stands still until somebody presses play.** Loading takes one computer longer than the other, and nobody should come back to a burning base.
- **The sign to the enemy** (`Guide.Hidden.cs`) only comes when all enemies are Easy computers and the coast has more than two start places. Against persons and from Medium on, finding him is part of the game.
- **Both computers go for the same friend.** That is for the thread about computers ([clever.md](clever.md)).

## Not reached

- Two who open their saves within the same 1.5 seconds each get their own match. One has to go back.
- Nobody has measured how much sooner an Easy enemy is found with the sign.
- No region of the war was won, survival was not played to its end, and the match between the two has no winner.
- A fallen friend was brought back by hand only in survival. In a usual match it is proven by the rules tests; by hand it was seen as far as the card NO BASE.
- Whether 25, 50 or 100 percent is right for a certain pair of friends: nobody has measured it.
