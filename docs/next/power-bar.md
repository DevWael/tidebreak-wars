# A vertical power bar

**The owner's words, December 31, 2026:** "we should also have power level like ra3, in vertical mode and good shape". Earlier: "the power and money should be visible around here", "power should have a bar instead of just numbers". The rules for all threads: [rules.md](rules.md). Branch: `power-bar`. Red Alert 3 is the taste, not the source: the idea of an upright meter beside the build menu, in our own form.

Today: a small flat bar under the number, beside money and army (see `design/shots/sea-power-hand.jpg`, at the right).

**What a player must see in a glance, without reading**
- How much power is made (the height), how much is used (how far it is filled), and what is left.
- Green: enough. Amber: nearly at the end. Red: too little, and then it must be felt: the filled part is above the mark, it pulses slowly (no strobe), and what stands still because of it is plain.
- What the building under the mouse or in work would take or give: a pale piece on the bar before one orders it. That is the most useful thing on it.
- Stolen or cut power (spies, weapons): the bar goes dark.

**Form**
- Upright at the edge of the build panel over its whole height, or the place that proves best: try three designs as real pictures in the game (day, night, small and large interface, 1280x720 and 3840x2160), let a fresh judge who knows the best games of this kind choose, and build the best. A piece of the machine, with depth, marks and glass, that belongs to our panel: docs/design-system.md, docs/battle-look.md.
- The number stays, small. A tooltip says made and used in few words. No new line of help.
- The panel gets no wider than 10 pixels at 1080, or takes nothing of the battlefield. In Arabic it stands on the side where the panel begins.
- It changes smoothly, and costs under 0.05 ms in a picture. Colours can be told apart by those who see red and green alike: the mark and the pulse say it too.

First to me: the three designs in one picture. The owner sees it before it goes into the game. Then the hash and the page `docs/power-bar.md`. Parts that show the battle screen, menus and languages pass.
