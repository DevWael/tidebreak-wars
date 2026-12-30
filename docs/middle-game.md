# From minute five to minute fifteen

The beginning of a match was looked at ([first-hour.md](first-hour.md)), and so was its end ([first-last.md](first-last.md)). This page looks at what is between them.

## The measure

The usual match: one against one and two against two, Medium and Hard, Storm Coast, Salt Coast and Great Delta, a slow sea, places and powers on. The match tool plays it between computers (`middle`, see below) and writes down every ten seconds what both sides have. From that:

| Word | What it is |
| --- | --- |
| **Open** | Nobody has won after 60 minutes |
| **Decided** | From here to the end the winner always has two thirds or more of all armies and buildings. Nobody ever turned such a match |
| **Drags** | The minutes from there to the end |
| **Lost** | What units and buildings that fell in minutes 5 to 15 had cost, in a minute, both sides together |
| **Quiet** | Minutes from 5 to 15 in which nobody loses anything |

And by hand with `tools/hand.py`, minute by minute: what did I decide, what did I wait for, what surprised me, was I ahead and did I know it?

## The three worst minutes

HAND

1. **Minutes 5 to 15: an army that waits for the sea.** A slow sea leaves the low ground open until minute 5, when nobody has an army, and closes it until minute 13. Whoever sends his army at minute 7 reads "in 7:38, waits for the sea". The money lies about, and all that the match has to show comes at once, at minute 15.
2. **The end that everybody knows.** A match goes on for 4.7 minutes after it is decided, one in six for more than eight. The winner gathers 50 units before a door behind which nobody stands any more, because he follows the same rule as at minute 10.
3. **The last buildings.** The army of the beaten side is gone, its main building too, and one drives from pump to pump.

![Minute 7: the army has to wait until minute 15](../design/shots/middle-was-waits.jpg)

## What was done

**The sea is out when the armies are ready.** The usual match begins at high water. The sea leaves from minute 3, **the low ground is open from minute 6 to 11**, and again from minute 22 to 27. Nothing else about the tide is changed. It is one number, `MatchChoice.SeaAtFirst` in `game/MatchChoice.Middle.cs`, and it goes for every usual match with a base and a slow sea. It does not touch Survival, Walking Island, Harbour, missions, CONQUEST or a sea that the player chose himself. The first match of a newcomer keeps its own beginning.

**The first army has a size.** With the new sea some commanders came at minute 6 with a handful, lost it before the first turrets, and with it the match: NATO won 130 of 208. Now a computer waits in that first low water until it has strength 16, and nobody lands before minute 6 (`src/Rules/Builder.First.cs`).

**A computer sees that it has won.** From minute 10 it asks every five seconds: have I looked at every enemy base in the last four minutes, and is my army larger than all that I know of theirs by a quarter? Then it does not gather any more and comes again after one minute, and with four times their army everything it has goes at once. It only knows what it has seen, as a person does. Medium, Hard and Admiral, never Easy (`src/Rules/Builder.Ends.cs`).

**A beaten computer blows up its base.** When a side of computers has lost its last main building and its army is less than a third of the strongest enemy's, its base goes up building by building, from the middle outward, within six seconds. Nobody has to look for the last pump. Never a side with a person in it, never before minute 5, never in Survival, missions or CONQUEST (`src/Rules/Match.Collapse.cs`).

![The base of a beaten computer goes up from the middle outward](../design/shots/middle-falls-1.jpg)

![Two seconds later](../design/shots/middle-falls-2.jpg)

There is no new text, no new voice and no new sign for any of this.

## What it brought

NUMBERS

## Decisions

- **Not a prize in the middle.** The places and the wild base are already there, and nobody could get to them at minute 7. A way there is worth more than one more thing to fetch.
- **"Decided" is not shown to the player.** Whoever is ahead sees it when the other base goes up.
- **The start of the sea now travels** in PLAY TOGETHER (`src/Together/Words.cs`), otherwise the computers would play different matches. Saves and replays had it already.
- **Matches of the rules without the game** (tests, old measurements) begin at low water as before. Only the game asks for the new sea.
- **A match of before goes on differently.** The computer thinks differently at the end, and a base can go up. A replay from an older version may end otherwise.

### Tried and left out

| | Why not |
| --- | --- |
| Medium gathers its army like Hard | No shorter, and the fights come later |
| Beginning at second 150, 180 or 240 of the tide | 180 was the best in the first 48 matches and no better than before in the next 48. With 240 a person has no money yet when the ground opens |
| First army of strength 22 | NATO won 25 of 40 |
| Only the end, without the sea | Drags fall from 4.4 to 3.4 minutes, the match is no shorter |

## What is not proven

NOTPROVEN

## The tool

```
dotnet run -c Release --project src/SpeedTest -- middle 1v1 48 Medium from=101 seafrom=300 table=FILE.tsv
tools/middle.py FILE.tsv             # one line for each kind of match
tools/middle.py --minutes FILE.tsv   # what each minute is made of
```

`2v2`, `Hard`, `map="Salt Coast"`, `threads=3` and `minutes=60` work too. `seafrom=0` is the sea as it was; it is also understood by `beginner`, `story` prints one match as it goes, `with=` is the sum of the numbers in `Thought`.
