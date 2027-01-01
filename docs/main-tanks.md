# The main tank

For 0.35. The Bulwark of the Soviet Union, the Halberd of NATO and the Panther of Germany are the main tanks. Players expect them to roll, and computers hardly ever built them. The brief is [next/main-tanks.md](next/main-tanks.md).

## Why nobody built the Bulwark

Counted on January 1, 2027, Hard, one against one, the usual match, seeds from 720000. `armies ... judge=FILE` writes what each free factory thinks of each unit, minute by minute. The first number is the score that decides, the one in brackets is the worth: how well the unit does for its money against what the computer expects.

| Minute | Bulwark, near maps | Its place among the units of its side | Before it from the same Foundry | Bulwark, far maps |
| --- | --- | --- | --- | --- |
| 4 to 8 | 520 (553) | 30th | Thunderhead 800 (746), Mule 570 (577) | 437 (580) |
| 8 to 12 | 515 (536) | 30th | Thunderhead 700 (666), Coil Crawler 556 (563) | 420 (540) |
| 12 to 16 | 518 (532) | 30th | Mule 720 (495), Thunderhead 700 (614), Coil Crawler 555 (550) | 400 (500) |
| 16 to 20 | 522 (533) | 28th | Thunderhead 680 (654), Mule 750 (491) | 375 (485) |

Near maps are Wadden Sea and Nile Delta, 40 matches each. Far maps are Storm Coast and Great Delta, a first look at 4 matches each.

It is **not the price and not the late Tech Works.** The factory has the choice hundreds of times and says no each time. Three things do it:

1. **The sum is a duel.** It adds up what one unit does to each enemy alone, and there the Bulwark is average: 530 to 580 of 1000. That it takes the fire for those behind it is nowhere in the sum.
2. **The sum punishes the slow twice.** On far maps the score loses another fifth because a slow unit "comes last and alone". But since armies march together (`World.March.cs`), nobody comes alone: the others wait.
3. **The Coil Crawler has the same price, speed and factory** and is rated a little higher each time, so the Bulwark is never the first choice.

The Halberd has the same trouble, but less: 530 to 570, place 26 to 32 on near maps.

## In the hand of a player

`fronts` lets two armies for the same money drive at each other on open ground. A number is what is left of one army less what is left of the other, in percent.

| 12,500 each, ten against ten | Mule | Skiff Lancer | Strider | Chameleon | Coil Crawler | Furnace | Thunderhead | Gun Truck |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Bulwark** | 89 | 75 | 80 | -5 | 59 | 32 | 31 | 40 |
| **Halberd** | 86 | 76 | 83 | 48 | 81 | 61 | -20 | -33 |
| **Panther** | 91 | 93 | 91 | 77 | 87 | 78 | 8 | -20 |

| 15,000 each | against Thunderheads alone |
| --- | --- |
| 20 % Bulwarks in front, the rest Thunderheads | 40 |
| **40 % Bulwarks in front** | **56** |
| 60 % Bulwarks in front | 46 |
| 40 % Mules, the rest Thunderheads | -17 |

So a player who builds tanks and puts guns behind them does the right thing. **The price and the strength stay as they are.** Only the computer did not know it.
