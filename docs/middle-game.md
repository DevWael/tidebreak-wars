# From minute five to minute fifteen

The beginning of a match was looked at ([first-hour.md](first-hour.md)), and so was its end ([first-last.md](first-last.md)). This page looks at what is between them.

## The measure

The usual match: one against one and two against two, Medium and Hard, Storm Coast, Salt Coast and Great Delta, a slow sea, places and powers on. The match tool plays it between computers (`middle`, see below) and writes down every ten seconds what both sides have. From that:

| Word | What it is |
| --- | --- |
| **Open** | Nobody has won after 60 minutes |
| **Decided** | From here to the end the winner always has two thirds or more of all armies and buildings. It says how long a match goes on after it is lost |
| **Drags** | The minutes from there to the end |
| **Lost** | What units and buildings that fell in minutes 5 to 15 had cost, in a minute, both sides together |
| **Quiet** | Minutes from 5 to 15 in which nobody loses anything |

And by hand with `tools/hand.py`, minute by minute: what did I decide, what did I wait for, what surprised me, was I ahead and did I know it?

## The three worst minutes

Four matches by hand, with a mouse and a picture every few seconds. The first two are before the change, the other two after it.

| Match | Decided | Waited for | Surprised by | Ahead, and known? |
| --- | --- | --- | --- | --- |
| **Before.** Storm Coast, Medium, minutes 5 to 16 | 5: what to build. 7: send the army. Then nothing until 15 | The sea, eight minutes. Money went from 6,500 to 19,600 | 15:20: his army on the low ground, a bomber base, rain and the ghost ship, all in one minute | No. Nobody came, and I saw nobody |
| **On the way** (the sea from second 240). Storm Coast, Medium, to minute 7 | 5: build or send? There was money for neither | Money | Nothing | No |
| **After.** Storm Coast, Medium, minutes 5:30 to 9 | 6:02: send 28. 6:48: go on or home? 7:39: guard the refinery? | Nothing | 8:52: eight tanks at my main building, because I had spent nothing for three minutes | Behind, and I knew it |
| **After.** Salt Coast, two against two, Hard, minutes 6 to 8 | 6:13: "Sea returns in 4:47", so now | Nothing | 6:17: my only hangar falls. 7:52: both enemies come together, and my friend shows that he is coming | Behind, and I knew it. The pause menu says 17 vents to 14 |

A fifth one began at minute 16 on Great Delta against Medium: with 111 units I came to his main building with airships and ships, he held it with his last tenth, and at minute 22 I had 47 left and 50,000 not spent. Something to decide every half minute, and no wait.

A picture takes this machine two seconds, so a hand here is slower than a player, and it lost two matches that a player might not have lost.

1. **Minutes 5 to 15: an army that waits for the sea.** A slow sea leaves the low ground open until minute 5, when nobody has an army, and it is dry again only at minute 16. Whoever sends his army at minute 7 reads "in 7:38, waits for the sea". The money lies about, and all that the match has to show comes at once, at minute 15.
2. **The end that everybody knows.** A match goes on for 4.7 minutes after it is decided, one in six for more than eight. The winner gathers 50 units before a door behind which nobody stands any more, because he follows the same rule as at minute 10.
3. **The last buildings.** The army of the beaten side is gone, its main building too, and one drives from pump to pump.

![Minute 7: the army has to wait until minute 15](../design/shots/middle-was-waits.jpg)

## What was done

**The sea is out when the armies are ready.** The usual match begins at high water. The sea leaves from minute 3, **the low ground is open from minute 6 to 11**, and again from minute 22 to 27. Nothing else about the tide is changed. It is one number, `MatchChoice.SeaAtFirst` in `game/MatchChoice.Middle.cs`, and it goes for every usual match with a base and a slow sea. It does not touch Survival, Walking Island, Harbour, missions, CONQUEST or any other speed of the sea. The first match of a newcomer keeps its own beginning, which has the ground open from minute 3 already.

**A coast for two begins later in the tide.** The numbers of this page are from the big coasts. On Wadden Sea, Nile Delta and White Sea the start at 300 made the Soviet Union win: NATO won 38% of 300 on Hard and 30% of 298 on Medium. So there the match begins at 420: the sea leaves at once, the low ground is open from minute 2 to 7 and again from 18 to 23, and NATO wins 55% and 54% of 300 and 299. Six starts were tried on 150 matches each, and the best was counted again with these new ones. It is close to the old start at 0: on Hard the first extractor falls after 2.7 minutes with both. The price: an army of minute 8 waits for the sea again. So against Easy it stays 300 on these coasts too, as long as no computer in the match is stronger. The beginner of the match tool, who saves up 40 units before he attacks, won 27 of 48 within 30 minutes with 300, 4 with 420 and 5 with 0; who sends 15 at once won 40, 35 and 36. A first extractor falls before minute 5 in 7% of the matches on Easy with 300, in 35% with 420 (150 each, two computers), and NATO wins 86 of 146 and 86 of 145.

**The first army has a size.** With the new sea alone some commanders came at minute 6 with a handful, lost it before the first turrets, and with it the match: NATO won 45 of 72. Now Medium, Hard and Admiral wait in that first low water until they have strength 16, and nobody lands before minute 6 (`src/Rules/Builder.First.cs`). Easy still comes with its two or three, as a visit.

**A computer sees that it has won.** From minute 10 it asks every five seconds: have I looked at every enemy base in the last four minutes, and is the army of my side two and a half times all that I know of theirs? Then it does not gather any more and comes again after one minute, and with four times their army everything it has goes at once. If it loses its army over it, it is over at once. It only knows what it has seen, as a person does. Medium, Hard and Admiral, never Easy (`src/Rules/Builder.Ends.cs`).

**A beaten computer blows up its base.** When a computer has lost its last main building and its army is worth less than a third of its strongest enemy's, its base goes up building by building, from the middle outward, within six seconds. Nobody has to look for the last pump. In a team only the beaten one goes, his friend takes over what is left of his army and plays on. Among three sides or more only the army that stands at his base counts, and a main building that engineers take spares the rest, because whoever takes it wants it. Never a side with a person in it, never before minute 5, never in Survival, missions or CONQUEST (`src/Rules/Match.Collapse.cs`).

![The base of a beaten computer goes up from the middle outward](../design/shots/middle-falls-1.jpg)

![Two seconds later](../design/shots/middle-falls-2.jpg)

There is no new text, no new voice and no new sign for any of this.

## What it brought

Computers against each other, the same coasts, countries and powers before and after; "after" has more matches in the first row because the unions were counted on it. ± is one standard error.

| | Matches | Length | Not over after 60 | Drags | Lost a minute, 5 to 15 | NATO : Soviet Union |
| --- | --- | --- | --- | --- | --- | --- |
| 1v1 Medium, before | 48 | 26.3 ± 1.4 | 0 | 4.7 ± 0.5 | 4,800 | 18 : 30 |
| **after** | 120 | 24.3 ± 1.0 | 2 | **2.7 ± 0.3** | **6,300** | 63 : 55 |
| 1v1 Hard, before | 48 | 34.3 ± 2.3 | 8 | 6.0 ± 0.7 | 8,100 | 15 : 25 |
| **after** | 48 | 28.0 ± 2.2 | 4 | 4.9 ± 0.7 | **9,200** | 19 : 25 |
| 2v2 Medium, before | 36 | 32.7 ± 1.6 | 1 | 7.6 ± 0.5 | 10,400 | (both levels) 48 : 21 |
| after | 36 | 33.6 ± 1.7 | 1 | 8.6 ± 0.7 | 12,100 | (both levels) 49 : 20 |
| 2v2 Hard, before | 36 | 33.3 ± 1.7 | 2 | 8.6 ± 0.6 | 14,400 | |
| after | 36 | 32.0 ± 2.0 | 2 | 8.1 ± 0.7 | 16,100 | |

- **The large fights begin at minute 7 and no longer at 14.** One against one on Medium loses 3,600 in minute 7 and 6,000 in minute 8; before, no minute had more than 2,800 until minute 14.
- First attack, second base, first great unit (1v1 Medium, medians): minutes 5.8, 17.8 and 10.7 before, 6.5, 16.5 and 10.6 after. Quiet minutes between 5 and 15: 1.2 before, 1.1 after.
- **Easy stays beatable.** A beginner against Easy with the sea as it was and with the new one, 48 matches each: won 40 % and 33 % within 30 minutes, lost none. Such a difference is chance. Against Medium he loses with both, after 18.3 and 18.6 minutes. Somebody who only builds up lasts 21.1 and 21.1 minutes against Medium.
- **The first main building** falls by minute 10 in 2 % of the matches one against one on Medium, before and after. Sooner than before only in two against two on Hard: 8 % before, 19 % after.
- **Eight players,** each for himself, Medium, Storm Coast and Great Delta, 8 matches each: 7 were over after an hour before, 8 after, and they are as long (45 and 46 minutes). A tick with eight rich Admirals takes 4.8 ms in the worst half minute, none more than 40 ms. A match loads as quickly as before.
- The last changes of the rules came after these rows. Counted again on the final state: 48 of one against one on Medium 23.6 ± 1.6 minutes, drags 3.2 ± 0.6, NATO 25, Soviet Union 23.
- One against one, both levels: NATO 82, Soviet Union 80.
- The last change, that in a team each beaten one goes by himself, came after the rows of one against one. Two against two was counted with it.

## Two against two: a friend who comes

**The question:** on Hard the first main building fell by minute 10 in one of five matches. Could the friend have helped, and did he not? `middle 2v2 48 Hard falls` tells of the last hundred seconds before each such fall, every five seconds: who stands there, what the friend has, and what he does.

**Yes, he could.** In 14 of 48 matches a main building fell before minute 11. The friend stood 500 to 650 m away with an army worth 16,000 to 26,000, and the enemies at the base were worth 4,000 to 19,000. Three things were wrong:

| | What happened | Now |
| --- | --- | --- |
| **Called too late** | The alarm came when the enemies before the base were already more than those who defend it: often 5 to 40 seconds before the fall. The way takes about 45 | It comes when they are three quarters of the defenders |
| **Seen too late** | Only enemies within 200 m counted, and an army gathers 200 to 350 m away | 280 m |
| **Bound** | In 5 of the 14 he marched on a joint attack for the very player whose base was burning, and an alarm could not reach him | He turns round when it is about the main building and he gets there within two minutes. Those who are not needed go on, and afterwards he does what a person asked him for before |

It is in `Match.Allies.cs` (`WatchBase`) and `Builder.Allies.cs` (`TurnToSave`), and it goes for the computer beside a person too. There is no new sign: his arrows and his ring are the ones of before.

| Two against two, three coasts, the same matches with and without | Without | With |
| --- | --- | --- |
| Hard: a main building falls before minute 11, 96 matches | 29 | **16** |
| Hard: the same before minute 10 | 22 | **9** |
| Hard, 36 whole matches: the first one falls by minute 12 | 33 % | 19 % |
| Medium, 72 whole matches: the first one falls by minute 12 | 37 % | **16 %** |
| NATO : Soviet Union, both levels, 106 matches | 72 : 34 | 63 : 43 |
| Length, both levels, 108 matches | 31.4 ± 0.9 | **34.5 ± 1.1** |

The whole matches were counted before the last word of the rule, that he only turns round for a main building and goes back afterwards.

**The price is three minutes.** Whoever is saved plays on, and the matches that were over soon after minute 11 are not there any more. Compared with 0.26 (33.0 ± 1.2 minutes, 72 matches) it is one minute and a half, which can be chance. To let the friend hear it sooner only until minute 12 was tried: just as long (34.4 ± 1.2), so it is not the late rescues, and that rule went out again.

| Tried and left out | Why not |
| --- | --- |
| The friend sends more after them when the danger grows | 8 falls of 48 instead of 7 |
| He comes with half of what would be needed | The same number of falls |
| Only the larger distance | 15 falls of 48, the same as without it. The threshold does nearly all of the work: alone 8 of 48, where 14 fell before and 7 with everything |

## Coasts for two

On Wadden Sea, Nile Delta and White Sea the match begins at second 420 and not at 300, because the unions are even there with it (`UsualMatch`). 24 matches of one against one for each number, medians:

| | First attack, Hard | Medium | Quiet minutes 5 to 15, Hard | Medium |
| --- | --- | --- | --- | --- |
| Wadden Sea, from 0 | 2.3 | 3.6 | 5.3 | 5.2 |
| 300 | 4.5 | 5.4 | 1.6 | 3.0 |
| **420** | 2.3 | 3.4 | 4.5 | 3.9 |
| Nile Delta, from 0 | 2.4 | 3.5 | 3.0 | 4.2 |
| 300 | 5.2 | 5.3 | 1.2 | 2.1 |
| **420** | 2.4 | 3.7 | 2.7 | 3.4 |

The ways are short, so an army is there at minute 2 to 4 and meets the first low water with 420. Then most of the armies wait for the next one at minute 18, as before: that is the price of even unions, a little less than with the sea from its beginning.

## Decisions

- **Not a prize in the middle.** The places and the wild base are already there, and nobody could get to them at minute 7. A way there is worth more than one more thing to fetch.
- **"Decided" is not shown to the player.** Whoever is ahead sees it when the other base goes up.
- **The start of the sea now travels** in PLAY TOGETHER (`src/Together/Words.cs`), otherwise the computers would play different matches. Saves and replays had it already. **Matches with friends replay as they were:** a match of two persons and two computers with this sea goes to a file, comes back and ends with the same fingerprint (`MiddleTests`), and two computers over a bad network stay together with it for half an hour (`TogetherTest village`, 2 of 2). Both need the same version of the game.
- **Matches of the rules without the game** (tests, old measurements) begin at low water as before. Only the game asks for the new sea.
- **A match of before goes on differently.** The computer thinks differently at the end, and a base can go up. A replay from an older version may end otherwise.

### Tried and left out

| | Why not |
| --- | --- |
| Medium gathers its army like Hard | No shorter, and the fights come later |
| Beginning at second 150, 180 or 240 of the tide | 180 was the best in the first 48 matches and no better than before in the next 48. With 240 a person has no money yet when the ground opens |
| First army of strength 22 | NATO won 25 of 40 |
| Partners who have won do not help each other any more | Two against two is no shorter: 34.4 minutes against 33.2 |
| Only the end, without the sea | Drags fall from 4.4 to 3.4 minutes, the match is no shorter |

## The next worst thing

**A decided match of two against two goes on for eight minutes.** Nothing here has changed that, and it is for 0.28. What is known: the winner knows that he has won and goes, but such a match is mostly decided around minute 15 to 20, when the low ground is under water, and the second base has to wait for the next low water at minute 22.

## What is not proven

- **How much shorter a match is.** Two minutes on Medium and six on Hard are one and two standard errors. That a decided match on Medium ends sooner, and that the fights begin at minute 7, is clear.
- **Two against two is not better.** It is as long as before, and a decided one drags on for eight minutes as before. The winner knows it and goes, but such a match is mostly decided around minute 15 to 20, when the low ground is under water, and the second base has to wait for the next low water. That partners stop helping each other then was tried and brought nothing. That each partner takes an enemy of his own was tried on December 31, 2026 (120 matches of two against two on Medium, Storm Coast and Great Delta): decided after 23.2 minutes and not 24.5, and 8.7 minutes more to the end and not 8.4.
- **NATO wins more matches of two against two** than the Soviet Union: 48 : 21 before and 49 : 20 with the new sea, 63 : 43 since friends come sooner. That is for the balance of countries.
- **Two against two is three minutes longer** since friends come sooner: see above.
- Whether a person hears the ring of his friend too often now. It still comes once in two minutes at most.
- **Ukraine** won 23 of 31 with the new sea and 10 of 27 before, Iran 10 of 28. Few matches for each, but the balance of countries should be counted again with `seafrom=300`.
- Whether a person of middling skill has more fun with it. No person has played it, and the hands above were slow.
- Maps other than the three coasts, and more than four players, were only run, not compared.
- By hand nobody has seen a base blow up. The pictures and the self-test show it.

## The tool

```
dotnet run -c Release --project src/SpeedTest -- middle 1v1 48 Medium from=101 seafrom=300 table=FILE.tsv
tools/middle.py FILE.tsv             # one line for each kind of match
tools/middle.py --minutes FILE.tsv   # what each minute is made of
```

`2v2`, `Hard`, `map="Salt Coast"`, `threads=3` and `minutes=60` work too. `seafrom=0` is the sea as it was; it is also understood by `beginner`, `story` prints one match as it goes, `with=` is the sum of the numbers in `Thought`.
