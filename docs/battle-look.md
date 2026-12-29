# The look of the battle

What one looks at for an hour: the ground, the sea, the units and the smoke, from the height at which one plays. It was made better by a climb: always the same twelve moments, always the same measures, fresh judges in every round.

![Before on the left, now on the right](../design/shots/look-before-now.jpg)

![The twelve moments at the end of the climb](../design/shots/look-now.jpg)

## The twelve moments

`tools/twelve.sh FOLDER` draws them at High, 1600 x 900, from the usual height, and puts them on one sheet. They come from seven matches between computers on seven maps, seen with the eyes of the first team. The panels are left out, bars and signs over units are there. `tools/twelve.txt` says which matches and which moments; "film ... moments" of `src/SpeedTest` finds them.

| Name | What | Where |
| --- | --- | --- |
| start | An empty base, 20 seconds after the start | Coral Isles |
| base | A base after 13 minutes | Amber Estuary, high water |
| march | 100 units on the march | Storm Coast |
| land | A large fight on land, over a base that falls | Amber Estuary |
| shore | A fight at the shore | Storm Coast |
| sea | A fight at sea | Coral Isles |
| giant | A giant among small ones | Storm Coast, high water |
| wrecks | Low water with wrecks | Wadden Sea |
| high | High water | Coral Isles |
| night | A fight at night | Great Delta |
| winter | Winter, a fight on snow | White Sea |
| desert | A large fight in the desert | Salt Coast |

The rules of 0.23 made other matches of the seven, so the moments were found anew on December 29, 2026: the same kinds, other fights. The scores of the climb below belong to the old ones. `clash=TICKS` in a line stages a fight of two armies, for a look that no match gives when one wants it, and `--day=Night` makes any moment dark. Until that day the tool played the last 8 seconds without the orders of the match; that is repaired.

## What the judges judge by

Written down before the first round, and not changed since. Ten points each. A judge gives one number for all twelve pictures together, and names the worst picture for it.

| Measure | 5 means | 9 means |
| --- | --- | --- |
| Mine and theirs | One finds out after some looking, by the bars and signs more than by the units | One second is enough, for each unit, without bars |
| Where the eye goes first | Trees, stains or signs are as loud as the fight | The fight, or the base, is the first thing in every picture, then its largest unit |
| Depth and light | Lit evenly, flat like a map | One sun, one colour of the shadow, near and far can be told apart |
| Colours that belong together | Each thing has the colours of its own maker | A few colours of one family, as if one hand had painted all of it |
| Ground | One sees the pattern repeat, or stains and hard edges of materials | Real land from a low aeroplane: large forms first, fine grain second |
| Units stand on the ground | They lie on it like stickers | Weight: shadow, dust and tracks, and the right size beside trees and doors |
| Water | A blue sheet with a white edge | Depth, swell and shore can be read, and one would like to touch it |
| Fire and smoke | Weak, or so thick that it hides who fights | One feels each hit, large ones more than small ones, and still sees the fight |
| Calm | Something blinks, shines or speckles everywhere | Where nothing happens the eye rests |

## The climb

| Measure | Round 0 | Round 1, before → after | Round 2 | Round 3 | Round 4 | Round 5 | From round 0 to round 5 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mine and theirs | 6, 5.5 | 6.5, 6 → 6, 6 | 6, 5.5 → 6.5, 5.5 | 6, 6 → 6.5, 6 | 6.5, 5.5 → 6.5, 6.5 | 6 → 6 | 5.5 → 6.5 |
| Where the eye goes first | 6, 6 | 5, 5.5 → 6, 6.5 | 6, 5.5 → 6.5, 5.5 | 6, 6 → 6.5, 6 | 5.5, 5.5 → 6, 6 | 6 → 6 | 5 → 6.5 |
| Depth and light | 7, 6.5 | 7, 6.5 → 7, 6.5 | 7, 7 → 7, 7 | 7, 7 → 7, 7 | 7, 7 → 7, 7 | 7 → 7 | 6.5 → 6.5 |
| Colours that belong together | 6, 5.5 | 5.5, 5 → 7, 7 | 6.5, 6.5 → 6, 6 | 6.5, 6.5 → 6.5, 6 | 7, 6 → 6.5, 6 | 6.5 → 6 | 5 → 7 |
| Ground | 5.5, 5 | 5, 5 → 6.5, 6.5 | 6.5, 6.5 → 6, 6 | 6.5, 6.5 → 6, 5.5 | 6, 6.5 → 6.5, 6.5 | 6 → 6.5 | 5 → 6 |
| Units stand on the ground | 6, 6 | 6, 6 → 6.5, 6.5 | 6, 6.5 → 6, 6 | 6, 6.5 → 6, 6.5 | 6.5, 6 → 6.5, 6 | 5.5 → 6.5 | 6 → 6.5 |
| Water | 6.5, 6.5 | 7, 7 → 7.5, 7 | 7, 7 → 7, 7 | 7.5, 7.5 → 7.5, 7.5 | 7, 7 → 7, 7 | 7 → 7 | 6.5 → 6.5 |
| Fire and smoke | 5.5, 5.5 | 5, 4.5 → 5.5, 5.5 | 5, 4.5 → 6.5, 5.5 | 5.5, 5 → 6.5, 6 | 5, 5 → 5.5, 6 | 5.5 → 5.5 | 4.5 → 6 |
| Calm | 5.5, 5.5 | 5.5, 5 → 7, 6.5 | 6.5, 6.5 → 6, 5.5 | 6, 6.5 → 6, 5.5 | 5.5, 5.5 → 6, 6 | 6.5 → 6 | 5 → 6.5 |
| **Mean** | **6.0, 5.8** | **5.8, 5.6 → 6.6, 6.4** | **6.3, 6.2 → 6.4, 6.0** | **6.3, 6.4 → 6.5, 6.2** | **6.2, 6.0 → 6.4, 6.3** | **6.2 → 6.3** | **5.4 → 6.4** |

![Round 0](../design/shots/look-round-0.jpg)

**Round 0, named by both, the heaviest first:** smoke as an opaque white ball over the fight; soft red, orange and lime stains on the ground; units in a crowd that melt together under their bars; tracks like printed hatching; patterns and hard edges (stripes of the terraces at night, the net of cracks in the ice, dotted carpets of weed, a boat in a cut-out patch of foam).

**Round 1.** From here on each judge sees both versions, does not know which is the newer one, and two others are asked each time. Both chose the new one. What changed: the land goes back to straw and olive (`one_hand.gdshaderinc`); light in the shadows; grain in the ground at the usual height too; tracks are pressed earth and no hatching; smoke through which one sees; a vent where nothing happens has a small sign, and its name comes with the mouse; quiet rings around wrecks; bars half as high; softer weed and ice. What the judges missed after it: enemy bars were too thin, seen and unseen ground too alike, greens too dry.

**Round 2.** One judge chose the new one, one the old one. What brought points stays: smoke that opens (also the cloud of the great bomb after eight seconds), an edge of light and a breath of its side on each hull, larger men under smaller signs, a line from the sign to its vent. What brought none went out again: brighter grass, ice in strong patches, tracks in a grey of their own.

From round 3 on "before" is always round 1, the last version that both had chosen.

**Round 3.** The low swells of the land get light and shade from numbers the ground already had. One judge chose the new one, one the old one: vehicles, smoke and ice better, but the shaded sides lay on the ground like mould, and wet mud got white flecks.

**Round 4.** Both chose the new one. The swells are less than half as strong and only where it is dry; hulls are darker at their feet and carry more of their side; less glitter; the great cloud opens further; an enemy squad's sign is smaller and darker. Still missing after it: light hulls looked dipped in paint, no trodden earth around buildings, lines from the signs that look like beams, crowds of aircraft that nobody can untangle.

**Round 5.** Against round 4 one judge, against round 0 the other. Both chose the new one; from round 0 the mean went from 5.4 to 6.4. A building stands in a yard of trodden earth, pale ships and vehicles keep their steel, a ship that is hurt has its bar again. After it, not judged again: the yards are darker with a broken edge, the ice is cooler than the snow, the lines have the colour of the side again (black ones brought nothing).

## Decided on the way

- The land lies back, the sides stand out: red and orange earth becomes ochre, for red belongs to a side. `land_tone` in `game/one_hand.gdshaderinc`.
- The low swells of the land are only light and shade, from a number the ground had already. They are weak on purpose (twice as strong looked like mould) and not where it is wet, where they make flecks.
- Smoke never hides who fights. The smoke power is as good as before by the rules; it looks thinner in the middle, and its edge says how far it goes. The cloud of the great bomb opens after 8 seconds.
- A bar comes below 88% of the health (buildings 80%, ships 97%), when chosen or pointed at, or always with the setting for it.
- A vent where nothing happens has a small sign. Its name comes with the mouse and from near; "contested" and "is taking it" are as loud as before.
- The yard of a building is painted once into the picture of the tracks and stays when the building is gone. It comes only from what the player sees, so it betrays nobody.
- Tracks are never deeper than 195 of 255: what is above that is a yard.

## Crowds that can be read

What no light could repair: many units in one place lay over each other. Now friends keep a little air between them (`World.Room.cs`, how it works is in [rules.md](rules.md#ways-of-moving)), and where eight or more stand, the lost burn shorter and sink sooner (`Battle.Throng.cs`; what the tide has drowned stays as long as before).

Measured with 144 trips of 50 units on Storm Coast, Salt Coast, Wadden Sea and Great Delta (`march` of the match tool), aircraft with 36 trips on the first two. "Over each other" means nearer than two thirds of what both need from the middle to the bow.

| | Before | Now |
| --- | --- | --- |
| Aircraft over each other, on the way with an attack-move | 52% | 3% |
| Aircraft over each other, at the goal | 91% | 0% |
| Vehicles over each other, on the way: move, attack-move | 10.0%, 10.3% | 8.0%, 8.7% |
| Vehicles over each other, at the goal: move, attack-move | 29%, 25% | 4%, 5% |
| Move: half are there after, nine of ten after | 102 s, 152 s | 100 s, 150 s |
| Attack-move: the same | 131 s, 172 s | 128 s, 170 s |
| Held up on the way: move, attack-move | 4.0%, 3.9% | 3.6%, 3.5% |
| 600 groups of 12 on Wadden Sea and Great Delta, where fords and the tide are: half, nine of ten | 88 s, 117 s | 88 s, 118 s |
| Drowned, of 21,600 vehicles in all these trips | 0 | 3 |

**Nobody wins more for it.** 72 whole matches of two equal computers, one side with it and one without, places changed: 33 to 33, 6 open (Salt Coast 8 to 11, Storm Coast 11 to 13, Wadden Sea 14 to 9). Both start places are as equal as before: of 96 mirrored matches 5 differed, without it 7.

**Where it is left out.** Ships, soldiers, giants, jets and whoever escorts. On bridges and ice, and wherever the sea comes earlier than where one stands. And in missions, sharp battles too: those are laid out by hand, and with it the pilots of the tests won two of them 20 of 40 times, 28 before. There the lost still make room sooner, and nothing else changes.

**A tick is as quick as before.** 800 units that fight for a minute (`war 800 1`, the middle of three runs in turns, four processors):

| | Before | Worked out, but nobody steps | Now |
| --- | --- | --- | --- |
| Great Delta | 10.75 ms | 10.76 ms | 10.71 ms |
| Salt Coast | 6.80 ms | 6.85 ms | 6.52 ms |
| Storm Coast | 6.70 ms | 6.81 ms | 6.51 ms |
| Wadden Sea | 2.74 ms | 2.74 ms | 2.73 ms |

Measured again on top of the lighter pushing (`3aa6b0b9`), the middle of five runs in turns: Great Delta 10.56 → 9.76 ms, Salt Coast 6.95 → 6.71, Storm Coast 7.05 → 7.01, Wadden Sea 2.84 → 2.95. One run differs from the next by more than that.

**Matches do not get longer.** 240 on Hard, the middle one without → with it: Storm Coast 38 → 37 minutes (over 40 minutes 27 → 23 of 60), Wadden Sea 17 → 15 (0 → 2 of 60).

One battle of two minutes on Wadden Sea took 11% longer (2.63 and 2.93 ms). Of that the rule is about 3%, measured in the same battle without stepping. The rest is another battle: who does not stand in his friend's way gets to shoot, so 23% were firing and not 20%, and 768 were left and not 746. Shots and looking for targets are what a tick is made of.

**Two fresh judges** saw six crowded moments, the same matches with the last 8 seconds without and with it. Both chose the new ones. Crowds (can one count them, and tell whose each is): 3.5 → 5.5 and 3.5 → 4.5; all nine measures: 6.2 → 6.6 and 5.9 → 6.1. The shore gained most. Still named: the bank at night, where blue and teal are one dark knot, and the middle of the fight in the smoke.

![Without it on the left, with it on the right, after 8 seconds](../design/shots/look-crowds.jpg)

**Tried and taken out: real rows.** Three lanes beside the way made groups 8% later and left as many over each other as without them. The way leads through the middle of cells, and whoever drives beside it gets stuck at each corner.

## Who shoots at whom, and who stands there in the dark

Both judges of the crowds still named the smoke in the middle of the fight and the bank at night.

**Smoke.** It was not the smoke of guns. It was the cloud of a base that falls, with a dozen aircraft fighting over it. Thinner smoke everywhere would have taken the weight from what dies. So the game now paints a small picture of where the living stand that the player sees (`game/Clearings.cs`, 192 x 192 points, after each tick), and each puff asks whether somebody lives behind it (`living.gdshaderinc`):

- Before the living three quarters of the smoke are gone, aircraft included. Where nobody lives it is as thick as ever, so a base falls as heavily as before.
- Over the living and in a great battle it also goes sooner, up to a third each.
- Who is hidden from the player leaves no gap: a hole in the smoke tells nothing that he does not see anyway. The smoke of a commander works the same way, and hides as much as before in the rules.
- From the usual height the embers in a burnt place glow a fifth as much. Under the smoke lay a carpet of orange crumbs, as fine and bright as the aircraft over it.

**The night.** The marks of a hull are lamps in the colour of its side, on top more than on the sides; vehicles and ships also have a small pool of that light under them. All sides are equally bright: dark green, violet and blue are lifted, mint and yellow are held back. Who hides has no pool of light. Nothing is drawn around anybody.

**Found on the way: a white blob on the sea at night.** Some corals had a colour below zero, which is no number any more once it is raised to a power, and the glow made a great white spot of each such point. Repaired in `seabed.gdshader`.

![Before on the left, now on the right](../design/shots/look-smoke-night.jpg)

**Four fresh judges**, two in each of two rounds, saw eleven moments of the same matches before and after, without knowing which is which. All four chose the new ones. In the second round, after the embers and the lamps on top:

| | Judge 1, before → now | Judge 2, before → now |
| --- | --- | --- |
| Does one see through the smoke who fights? | 5 → 6.5 | 5 → 6.5 |
| Can one count at night, and tell whose each is? | 6 → 7.5 | 5.5 → 7 |
| All nine measures | 6.3 → 6.7 | 6.0 → 6.5 |

A part of the gain at night is the white blob that is gone: one judge gives half a point to a point for it. Two things that they named were changed after the last round, so no judge has seen them: mint shone a little too much and shines less now, and the road of ice that a vehicle lays over water looked like tiles and lies in floes now.

**What it costs.** Where the living stand: 0.12 ms after each tick in a slow Debug build. No new look into a picture for a point of the screen, no new layer. One picture in the software renderer, 1600 x 900, the middle of 21 in turns: a base that falls 4.96 → 4.59 s, the fight at night 4.09 → 3.90 s. That is within what one run differs from the next.

**With HDR**, on the copy of the engine that believes in a screen with four times white: 0.10 % of the falling base, 0.12 % and 0.32 % of two fights at night are above white. The lamps on the hulls look the same as without it; middle tones are 2 to 3 of 255 away.

**Still named.** A dozen aircraft in one place over wrecks are a knot also without smoke: their number cannot be read, and who shoots at whom only by the few bright shots.

## What it costs

| What | Round 0 | Now |
| --- | --- | --- |
| Looks into pictures for one point: ground, sea, units, and every other shader (`--budget`) | 45, 32, 8 | the same, each one |
| Triangles, all twelve moments together | 6,270,761 | 6,266,089 |
| Drawings, all twelve together | 5,816 | 5,734 |
| Variants of shaders | | none new |
| Transparent layers | | none new; thinner smoke is the same number of puffs |
| One picture, software renderer, 1600 x 900, middle of 14: a base from above | 4.97 s | 4.65 s |
| The same: a fight at the shore | 4.07 s | 4.10 s |

The times are those of the same program with the shaders of round 0 and with those of now, in turns.
Yards are painted on the thread that paints the tracks, not on the one that draws. All of this table is only drawing; what changed in the rules stands above.

## Seen besides the twelve

Low, Medium and the Compatibility renderer, a base from near (75 m), and two moments as somebody sees them who cannot tell red from green: blue stays apart, and the diamonds and discs carry the rest.

## Not reached, not proven

- The border of what is in sight is still a rather hard circle. Fraying it for nothing in the shader was tried and could hardly be seen, so it went out. Making it really wider needs a second, blurred picture of what is in sight, worked out in `game/Fog.cs` whenever units move: that costs time on the thread that draws.
- No picture got a 9. The best measures are at 7, light and water, where this work moved nothing.
- Nobody has seen it on a real graphics card, nor on the owner's MacBook.
- The film of the first screen was taken before this. Its six shots still work, but it shows the land in the old colours until somebody takes it again.
