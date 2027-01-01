# An evening of two friends

Nour and Sami play the finished game for Linux, each on a computer of his own: own network card, settings folder and window. Both screens are looked at in the same moment all the time. The task: [next/two-friends.md](next/two-friends.md). `tools/friends.py` makes the two computers, and `prints` compares what both had.

Nour plays in English. Sami plays in Arabic with the largest letters from the second match on, for a while with a quarter of one processor.

![The same moment of a battle, left Nour, right Sami](long-run/two-friends-first.jpg)

## Both had the same match

`prints` reads the replays of both: every order, and the fingerprint of every minute. All eight were the same. The game compares by itself every five seconds too, and never wrote that something differs.

| | Match | How far | What went wrong on purpose | Orders, the same in both |
| --- | --- | --- | --- | --- |
| 1 | Together against two Hard computers, Storm Coast; saved at 9:05 and gone on | 9:11 | cable out for 1 s and for 10 s, Sami's program dies, Nour (the host) leaves | 654 |
| 2 | Against each other, Storm Coast, to the end | 3:41 | the host leaves and comes back | 30 |
| 3 | Together on a new coast | 2:16 | Sami's picture hangs for 2 s | 85 |
| 4 | The walking island | 4:27 | cable out for 1 s | none |
| 5 | The mission for two "The Mount"; saved at 11:05 and gone on | 11:22 | | 2 |
| 6 | War for the coast, first round, to its end | 0:48 | both give up their bases | 27 |
| 7 | Four against four, Hard, Storm Coast; saved at 8:44 and gone on | 9:13 | cable out for 1 s and for 9 s, the program of each dies once, also the host's | 2,502 |
| 8 | Survival, Easy, Storm Coast, until the waves had both bases | 18:43, four waves | | none |

An earlier survival, to 0:50 with Sami slow, was looked at only: its programs were stopped before they wrote a replay.

![Against each other](long-run/two-friends-against.jpg)
![The war for the coast: both point at the same town](long-run/two-friends-war.jpg)
![Four against four after seven and a half minutes](long-run/two-friends-eight.jpg)
![One of them has given up. He is at the table already, and the other one still reads](long-run/two-friends-table.jpg)
![Survival: both begin beside each other](long-run/two-friends-survival.jpg)

## What was found, worst first

| | Match | What each saw | State |
| --- | --- | --- | --- |
| 1 | all | One picture hangs for two seconds, and both play in slow motion for up to a quarter of a minute. In the 6 s after it the match went on for 4.3 s, after a hang of 4 s for 2.7 s | repaired: how quickly he plays what he missed tells how quick his computer is. Seen in the game: 20 s with a hang of 2 s gave 18 s. Test `Whose_picture_hangs_once_is_not_slow_afterwards` |
| 2 | 1 | Nour presses pause while a computer counts as slow. Both read WAITING with the name of the other for up to 18 s, and not PAUSED with the key that goes on | repaired, seen in the game. Test `In_a_pause_and_without_the_host_nobody_waits_for_a_slow_computer` |
| 3 | survival | "Together against computers", then "Survival": the two Hard enemies became friends, and the level fell to Easy | repaired: they leave, and the waves take their level. Seen in the game. Back from survival the enemies have the level of the waves; the first repair had lost it, and a judge who read it found that. Their countries are drawn anew. Test `The_waves_take_the_place_of_the_enemies_at_the_table_and_friends_stay`, and the level in the self-test part `together` |
| 4 | 6 | In a new war France was an enemy. Sami came with France and was Germany without a word, and his own commander stood against him | repaired: before the first round the enemy takes another country. Test `Before_a_war_begins_the_power_gives_way_and_not_the_friend`. Later, and when somebody asks for the country of an enemy, it stays as it was |
| 5 | 1, 7 | The page that loads a saved match had no name for the friend | repaired, seen in the game. No test |
| 6 | 7 | The host is gone, and Sami sees the hourglass beside his own name too | repaired, in the test of 2. Not seen again in the game |
| 7 | 1 | Once a press on start place 8 did nothing while Nour chose something in the same moment | not seen again in 26 tries, 20 of them with the cable out for 0.15 s again and again. All presses on two different places arrived. When both want the same place one gets it, and the other sees that name there |
| 8 | 1 | COME BACK to somebody who still loads his save shows only "Connecting" until he is there, about a minute here | open, small |
| 9 | all | Largest letters, Arabic: the line under "Quick match" is cut off | open, small |

### The first evening of two who have read nothing

Both begin with empty folders, type no name and choose no country.

| Where one asks "what now?" | State |
| --- | --- |
| The first page of somebody new has PLAY, QUICK MATCH and MORE, and nothing for two | repaired: PLAY TOGETHER stands there |
| The next day their match is nowhere: CONTINUE is only for matches alone, and the page for playing together knew nothing of it. It was behind "Your matches" | repaired: it stands at the top of that page with the name of the friend, the coast and the time. One press, and the friend finds COME BACK at the same place. Self-test part `friends` |
| A computer that was slow for long and is quick again came back to full speed by a twentieth a second | repaired: full speed after five seconds. A computer that stays slow runs as evenly as before. Test `A_computer_that_gets_quick_again_is_soon_at_full_speed_and_a_slow_one_does_not_swing` |

Everything between was clear without a word: one card with JOIN, READY, START, "Player" and "Player 2" in two colours, and the first steps of the base on both screens.

### Rules that were changed after it

- **To the table goes who presses.** One press took everybody there, also who still read the result. Now each stays as long as he likes. His key says who waits, START says who is missing, and the next match begins when all are there. Self-test part `evening`.
- **Against each other one can give up.** Whoever left was replaced by a computer, and the other one had to beat that. Tests in `GiveUpTests`, self-test part `evening`.
- **Friends in survival begin beside each other.** Without a chosen place they could be far apart, with computers between them. Test `Friends_in_survival_begin_as_near_to_each_other_as_the_coast_allows`.
- **Who comes back to a saved match** read only "Connecting" while his friend loaded it. Now it says who is loading.
- **The line under QUICK MATCH** was cut in Arabic with the largest letters. Now it leaves the country out, and then the coast, until the rest fits.
- **Two without a name** were both "Player" when the second one opened their saved match. Test `Two_without_a_name_are_told_apart_also_when_the_second_one_opens_it`.

All of it was played in the finished game again, one of the two in Arabic with the largest letters: giving up, also while the other one had pressed pause; the table with one who still reads, looks at the story of the match, or whose friend goes home meanwhile; survival; and the evening of two who have read nothing, up to the next day, when both found their match at the top of PLAY TOGETHER and went on in the same moment.

- It stays as it is: who comes back pays for what the computer has ordered. He gets an army that lived on, and he can cancel what he does not want.

## What went well

- A match is found in less than three seconds. The guest needs five presses from the main menu to READY.
- Both open a table in the same moment: one of them gets JOIN, "Sami has a match open too".
- The host leaves the table: "The host has left", and the list is there again.
- After the cable was out for a second nobody notices anything. After ten seconds both had read WAITING, and it goes straight on.
- A program dies, also that of the host: WAITING, after eleven seconds (the host: about fourteen) a computer plays for him, and COME BACK brings him into the same moment with the same army. In four against four that took a minute here.
- Whoever loads longer is waited for, and both begin together.
- Help: the sign on the small map, 500 money with one press, a turret in the base of the friend, and NO BASE with the word that a friend can give a base vehicle.
- In survival two circles show who wants the next wave now.
- In the mission each sees his own goal and that of the friend under it. Both change in the same moment.
- In the war each sees the pointer and the flag of the other.
- Arabic with the largest letters beside English: nothing else was cut off or lay over something.

## Decided here

- When the last person of a side gives up the side is beaten, also when a computer stands beside him. Nobody wants to hunt down the helper of somebody who has gone.
- Whoever gives up in a pause between two ends the pause too: nothing happens while a match stands still, and he would not know why.
- Nobody is pulled from his result either when the host goes home meanwhile. He learns it with his next press.
- A computer that hangs once is not slow. One that is always slow still slows the match for all, as before.
- In a pause nobody waits for a slow computer. Somebody who is away or loads still comes before the word PAUSED, for without him it cannot go on.
- A new war makes room for the countries of the friends, not the other way round, as long as its union has a country left. It is the same union and the same colour, so nothing else of the war changes.

## Not proven, not reached

- **No controller.** The machine has no device for one. What the self-test does with a controller in a match together is another thing than a hand.
- **No graphics card.** Pictures took up to a second. Smoothness, and how slow a really slow computer feels, cannot be judged here. Between two looks the windows were tiny, or the match would have crawled.
- **No real network.** The cable and the wall between the two are made by the program `ip`. No wireless, no Windows, no Mac.
- **Three matches were played to their end**: a survival that the waves won, and two that were ended by selling the base. No mission and no whole war to the end, and no victory in a fight.
- After the last two repairs (the level after survival, and the countries of friends who are not there) only survival was played again in the finished game.
- **Giving up in a team was not played in the finished game**: it needs three persons, and the machine has room for two. The rules tests and the self-test have it. The same is true for a third friend at the table, and for the map of a war that waits for somebody who still reads.
- Two friends who leave each other in the middle and go on in two halves were not tried.
