# The bar of the power

An upright glass tube in a housing of steel, at the side of the small map and in one frame with it. The owner's wish of December 31, 2026: "power level like RA3, in vertical mode and good shape", and after the first pictures: next to the map, not next to the cards.

![Its six states, by day: enough, the mouse on a factory, the mouse on a plant, nearly at the end, too little, cut by a spy](../design/shots/power-bar-states.jpg)

## What it says

| One sees | It means |
| --- | --- |
| The white collar with its point | So much is made |
| The light in the tube | So much is used. Between both is what is left |
| Green, amber, red | Enough; less than an eighth is left; too little |
| Stripes above the collar, a red housing that beats slowly, a red lamp | Too little. However small it is, the light stands at least 28 points above the collar |
| A bright piece that breathes | What the building under the mouse, or in the hand, would take, never less than 5 points high. Striped where it is more than there is |
| A pale green piece with a second line | What the plant under the mouse would give |
| Only an outline | What is in work |
| Dark stripes above the collar | Plants that stand still: hacked or stunned |
| All dark, the glass and the sign in the lamp broken, a soft spark every 2.7 seconds | A spy has cut the power. Cold light climbs: at the collar the power is back |

The number stays in the row with the money. The card at the mouse has made and used, or the time until the power is back.

**What stands still because of it** has one sign, a small red ring with a flash: over each defence without power, on the page of the defences, and beside the time of everything that is made at half speed.

![In Arabic, at night, 1280 x 720 with the largest letters](../design/shots/power-bar-arabic.jpg)

## How it is made

- `game/power_bar.gdshader` paints it in one piece, without any picture. `game/PowerBar.cs` tells it a few numbers, and they glide.
- The scale has fixed steps (100, 150, 200, 250, 300, 400 ...) with at most eight marks, and always keeps room for the largest plant, so the collar goes up with each new plant. When a step is full, all of it glides to the next.
- Its glass is as high as the small map, and the lamp stands above it, beside the clock. One rim of steel goes around the map and joins the housing.
- **No map is smaller for it, and the panel is as wide as before.** The room for the map was wider than most maps, and the bar takes 26 points of that. A wide map with the smallest interface needs up to 18 more: then only the frame of the map grows, and the steel steps back below it.
- The point of the collar lies over the battlefield. In Arabic the bar stands at the right, at the edge of the screen, where reading begins; there the point has no room, and the collar says it alone.
- Red and green are never alone: the collar, the stripes and the lamp say the same.
- It costs the program 0.006 ms for a picture. What the shader costs on a real graphics card nobody has measured; it looks into no picture and covers 29 x 430 points.
- In a replay and in matches without bases there is none.

## Decided

- **It beats as long as the power is too low,** also while a graver alarm has the colour of the others ([interface.md](interface.md#one-alarm-at-a-time)). The owner wants it to be felt. It takes 1.7 seconds from bright to bright and never goes out. The number keeps to the old rule.
- **Beside the map,** the owner's choice. There it has one length on every page of the menu, so the eye can learn it. The first version stood beside the cards.

## The choice

Three designs were built and photographed in the game, by day at 1920 x 1080 and at night at 1280 x 720. A fresh judge who did not know our opinion gave points. The form is that of 1, the place is close to that of 2:

![The three designs](../design/shots/power-bar-drafts.jpg)

| | 1, tube beside the cards | 2, cells beside the small map | 3, line along the whole panel |
| --- | --- | --- | --- |
| Understood at a glance | 7 | 6 | 6 |
| What comes | 7 | 5 | 7 |
| Alarm | 6 | 5 | 6 |
| Beauty | 7 | 6 | 5 |
| Small screen | 6 | 4 | 5 |
| **Together** | **33** | **26** | **29** |

What was named as weakest in the tube was repaired: the glass is a third wider, too little has stripes, lamp and housing, the cut has its broken sign and the climbing light, what is in work and what is at the mouse look different, and the marks are longer.

The two other designs can still be started from commit 71f88875, with `--power-form=2` or `3`.

## Tests

`PARTS=powerbar tools/selftest.sh` tries all states, both directions of reading, three sizes and the time. `PARTS=power tools/screens.sh FOLDER` (or `power-night`) takes the pictures; `--states=25` only the second and the fifth.
